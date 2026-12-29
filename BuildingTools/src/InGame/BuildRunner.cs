using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// Carries out plans, and undoes and redoes them. New pieces are always built before old ones are removed,
    /// so nothing that rests on them loses its support in between.
    /// </summary>
    internal sealed class BuildRunner
    {
        private static readonly AccessTools.FieldRef<Piece, long> CreatorField = AccessTools.FieldRefAccess<Piece, long>("m_creator");

        public const string TooFarAway = "You are too far away. Go closer to what you want to undo or redo.";

        private readonly PieceBuilder _builder = new PieceBuilder();
        private readonly BuildHistory _history = new BuildHistory();

        public bool IsBuilding => _builder.IsBuilding;

        public static MaterialBalance BalanceOf(Player player, BuildPlan plan)
        {
            MaterialBalance balance = CostOf(player, plan.Pieces);
            balance.Add(RecoveredFrom(player, plan.ReplacedPieces.Select(piece => new ReplacedPiece(piece))));
            return balance;
        }

        /// <summary>The reason why the plan cannot be carried out here, or null.</summary>
        public static string FindProblem(Player player, BuildPlan plan, MaterialBalance balance)
        {
            if (!balance.CanAfford(player))
            {
                return "Not enough materials: " + balance.Describe(player);
            }

            IEnumerable<Piece> kinds = plan.Pieces.Select(planned => planned.Piece).Concat(plan.ReplacedPieces).Distinct();
            if (kinds.Any(piece => !HasStation(player, piece)))
            {
                return "$msg_missingstation";
            }

            if (plan.ReplacedPieces.Any(piece => !piece.m_canBeRemoved))
            {
                return "$msg_cantremovenow";
            }

            return FindPlaceProblem(plan.Pieces.Select(planned => planned.Position)
                .Concat(plan.ReplacedPieces.Select(piece => piece.transform.position))
                .ToList());
        }

        /// <param name="paidByGame">The game takes the materials for one of these itself. Null when it does not.</param>
        public void Build(Player player, BuildPlan plan, Piece paidByGame)
        {
            BuildJob job = new BuildJob
            {
                Pieces = plan.Pieces,
                ReplacedPieces = FromStrongToWeak(plan.ReplacedPieces).Select(piece => new ReplacedPiece(piece)).ToList(),
                IsCheated = IsCheated(player, plan.Pieces)
            };
            job.Recovered = RecoveredFrom(player, job.ReplacedPieces);
            MaterialBalance balance = CostOf(player, job.Pieces);
            balance.Add(job.Recovered);
            if (paidByGame != null && !MaterialBalance.IsFree(player, paidByGame))
            {
                balance.AddPieces(paidByGame, -1);
            }

            balance.Settle(player, job.IsCheated || job.ReplacedPieces.Exists(replaced => replaced.IsCheated));
            CountInStatistics(job);
            _builder.StartBuilding(player, job.Pieces, job.IsCheated, builtIds =>
            {
                job.BuiltPieceIds = builtIds;
                _history.AddNew(job);
                RemoveWhenComplete(job.ReplacedPieces.ConvertAll(replaced => replaced.Id), builtIds.Count == job.Pieces.Count);
                if (BuildingToolsPlugin.Instance.IsLoggingDetails.Value)
                {
                    BuildingToolsPlugin.Instance.StartCoroutine(LogWhatStands(builtIds));
                }
            });
        }

        /// <summary>For a piece that the game has built and taken the materials for.</summary>
        public void RememberPlaced(Player player, PlannedPiece placed, ZDOID id, bool isCheated)
        {
            placed.IsPaid = !MaterialBalance.IsFree(player, placed.Piece);
            _history.AddNew(new BuildJob
            {
                Pieces = new List<PlannedPiece> { placed },
                ReplacedPieces = new List<ReplacedPiece>(),
                Recovered = new MaterialBalance(),
                IsCheated = isCheated,
                BuiltPieceIds = new List<ZDOID> { id }
            });
        }

        /// <summary>For a piece that the game has removed and given the materials back for.</summary>
        public void RememberRemoved(Player player, ReplacedPiece removed)
        {
            List<ReplacedPiece> removedPieces = new List<ReplacedPiece> { removed };
            _history.AddNew(new BuildJob
            {
                Pieces = new List<PlannedPiece>(),
                ReplacedPieces = removedPieces,
                Recovered = RecoveredFrom(player, removedPieces),
                IsCheated = removed.IsCheated
            });
        }

        /// <summary>Returns the reason why the piece could not be moved, or null.</summary>
        public string Move(Player player, Piece piece, Pose place)
        {
            MovedPiece move = new MovedPiece
            {
                Id = piece.GetComponent<ZNetView>().GetZDO().m_uid,
                Before = new Pose(piece.transform.position, piece.transform.rotation),
                After = place
            };
            string problem = MoveTo(player, move, place);
            if (problem == null)
            {
                _history.AddNew(new BuildJob
                {
                    Pieces = new List<PlannedPiece>(),
                    ReplacedPieces = new List<ReplacedPiece>(),
                    Recovered = new MaterialBalance(),
                    Move = move
                });
            }

            return problem;
        }

        private string MoveTo(Player player, MovedPiece move, Pose place)
        {
            GameObject pieceObject = ZNetScene.instance.FindInstance(move.Id);
            if (pieceObject == null || Vector3.Distance(player.transform.position, place.position) > BuildingToolsPlugin.Instance.UndoDistance.Value)
            {
                return TooFarAway;
            }

            string problem = PieceTransfer.FindProblem(player, pieceObject.GetComponent<Piece>()) ?? FindPlaceProblem(place.position);
            if (problem != null)
            {
                return problem;
            }

            ZDOID oldId = move.Id;
            ZDOID newId = PieceTransfer.Move(player, pieceObject, place);
            if (newId.IsNone())
            {
                return "This cannot be moved";
            }

            move.Id = newId;
            _history.RenamePieces(new List<ZDOID> { oldId }, new List<ZDOID> { newId });
            return null;
        }

        private string UndoMove(Player player, BuildJob job)
        {
            string problem = MoveTo(player, job.Move, job.Move.Before);
            if (problem == null)
            {
                _history.MoveToUndone(job);
            }

            return problem ?? "Moved the piece back";
        }

        private string RedoMove(Player player, BuildJob job)
        {
            if (!Exists(job.Move.Id))
            {
                return "The piece is gone, so this cannot be redone";
            }

            string problem = MoveTo(player, job.Move, job.Move.After);
            if (problem == null)
            {
                _history.MoveToDone(job);
            }

            return problem ?? "Moved the piece again";
        }

        /// <summary>Shows in the log whether the prediction of what falls was right.</summary>
        private static IEnumerator LogWhatStands(List<ZDOID> builtIds)
        {
            const float SecondsToSettle = 15f;
            yield return new WaitForSeconds(SecondsToSettle);
            if (ZDOMan.instance != null && ZNetScene.instance != null)
            {
                int standing = builtIds.Count(Exists);
                BuildingToolsPlugin.Log.LogInfo($"{SecondsToSettle} seconds later {standing} of {builtIds.Count} pieces still stand");
            }
        }

        /// <summary>
        /// Undo builds the old pieces in this order. Those near the walls come first, or the others would hang in the
        /// air and fall.
        /// </summary>
        private static IEnumerable<Piece> FromStrongToWeak(IEnumerable<Piece> pieces) => pieces.OrderByDescending(SupportReader.StrengthOf);

        /// <summary>Returns a message for the player.</summary>
        public string Undo(Player player)
        {
            _history.ForgetLastWhile(IsGonePiece);
            BuildJob job = _history.LastDone;
            if (job == null)
            {
                return "Nothing to undo";
            }

            if (job.Move != null)
            {
                return UndoMove(player, job);
            }

            List<int> remaining = Enumerable.Range(0, job.BuiltPieceIds.Count).Where(i => Exists(job.BuiltPieceIds[i])).ToList();
            List<ZDOID> remainingIds = remaining.ConvertAll(i => job.BuiltPieceIds[i]);
            MaterialBalance balance = new MaterialBalance();
            foreach (PlannedPiece planned in remaining.Select(i => job.Pieces[i]).Where(planned => planned.IsPaid))
            {
                balance.AddPieces(planned.Piece, -1);
            }

            balance.Add(job.Recovered, -1);
            string problem = FindDistanceProblem(player, job) ?? FindRemovalProblem(remainingIds);
            if (problem == null && !balance.CanAfford(player))
            {
                problem = "Not enough materials to undo: " + balance.Describe(player);
            }

            if (problem != null)
            {
                return problem;
            }

            balance.Settle(player, job.IsCheated);
            _history.MoveToUndone(job);
            List<ZDOID> oldIds = job.ReplacedPieces.ConvertAll(replaced => replaced.Id);
            List<PlannedPiece> oldPieces = job.ReplacedPieces.ConvertAll(replaced => replaced.Placement);
            bool isCheated = job.ReplacedPieces.Exists(replaced => replaced.IsCheated);
            _builder.StartBuilding(player, oldPieces, isCheated, restoredIds =>
            {
                _history.RenamePieces(oldIds, restoredIds);
                KeepRuinsWithoutOwner(job.ReplacedPieces);
                RemoveWhenComplete(remainingIds, restoredIds.Count == oldPieces.Count);
            });
            return "Undid " + CountOf(remaining.Count + oldPieces.Count);
        }

        /// <summary>Returns a message for the player.</summary>
        public string Redo(Player player)
        {
            BuildJob job = _history.LastUndone;
            if (job == null)
            {
                return "Nothing to redo";
            }

            if (job.Move != null)
            {
                return RedoMove(player, job);
            }

            List<ZDOID> replacedIds = job.ReplacedPieces.ConvertAll(replaced => replaced.Id);
            if (!replacedIds.TrueForAll(Exists))
            {
                return "The old pieces are gone, so this cannot be redone";
            }

            MaterialBalance recovered = RecoveredFrom(player, job.ReplacedPieces);
            MaterialBalance balance = CostOf(player, job.Pieces);
            balance.Add(recovered);
            string problem = FindDistanceProblem(player, job) ?? FindRedoProblem(player, job, balance) ?? FindRemovalProblem(replacedIds);
            if (problem != null)
            {
                return problem;
            }

            job.Recovered = recovered;
            job.IsCheated = IsCheated(player, job.Pieces);
            balance.Settle(player, job.IsCheated);
            List<ZDOID> oldIds = job.BuiltPieceIds;
            _builder.StartBuilding(player, job.Pieces, job.IsCheated, builtIds =>
            {
                _history.RenamePieces(oldIds, builtIds);
                job.BuiltPieceIds = builtIds;
                _history.MoveToDone(job);
                RemoveWhenComplete(replacedIds, builtIds.Count == job.Pieces.Count);
            });
            return "Redid " + CountOf(job.Pieces.Count + replacedIds.Count);
        }

        private static bool IsGonePiece(BuildJob job)
        {
            return job.Move == null
                ? job.Pieces.Count == 1 && job.ReplacedPieces.Count == 0 && !job.BuiltPieceIds.Exists(Exists)
                : !Exists(job.Move.Id);
        }

        private static string CountOf(int pieces) => pieces == 1 ? "1 piece" : $"{pieces} pieces";

        /// <summary>Ruins give back only a third. Built again by the player they would give back everything.</summary>
        private static void KeepRuinsWithoutOwner(List<ReplacedPiece> restored)
        {
            foreach (Piece piece in restored.Where(replaced => !replaced.IsPlacedByPlayer)
                .Select(replaced => ZNetScene.instance.FindInstance(replaced.Id)?.GetComponent<Piece>())
                .Where(piece => piece != null))
            {
                CreatorField(piece) = 0L;
                piece.GetComponent<ZNetView>().GetZDO().Set(ZDOVars.s_creator, 0L);
            }
        }

        private static MaterialBalance CostOf(Player player, IReadOnlyList<PlannedPiece> pieces)
        {
            MaterialBalance balance = new MaterialBalance();
            foreach (IGrouping<Piece, PlannedPiece> group in pieces.GroupBy(planned => planned.Piece))
            {
                bool isPaid = !MaterialBalance.IsFree(player, group.Key);
                balance.AddPieces(group.Key, isPaid ? group.Count() : 0);
                foreach (PlannedPiece planned in group)
                {
                    planned.IsPaid = isPaid;
                }
            }

            return balance;
        }

        private static MaterialBalance RecoveredFrom(Player player, IEnumerable<ReplacedPiece> replacedPieces)
        {
            MaterialBalance balance = new MaterialBalance();
            foreach (ReplacedPiece replaced in replacedPieces.Where(old => !MaterialBalance.IsFree(player, old.Placement.Piece)))
            {
                balance.AddRemoval(replaced);
            }

            return balance;
        }

        private static string FindRedoProblem(Player player, BuildJob job, MaterialBalance balance)
        {
            if (!balance.CanAfford(player))
            {
                return "Not enough materials to redo: " + balance.Describe(player);
            }

            return job.Pieces.Select(planned => planned.Piece).Distinct().All(piece => HasStation(player, piece))
                ? FindPlaceProblem(job.Pieces.Select(planned => planned.Position).ToList())
                : "$msg_missingstation";
        }

        public static string FindPlaceProblem(Vector3 position) => FindPlaceProblem(new List<Vector3> { position });

        private static string FindPlaceProblem(List<Vector3> positions)
        {
            if (positions.Exists(Location.IsInsideNoBuildLocation))
            {
                return "$msg_nobuildzone";
            }

            return positions.TrueForAll(position => PrivateArea.CheckAccess(position, 0f, false)) ? null : "$msg_privatezone";
        }

        private static string FindDistanceProblem(Player player, BuildJob job)
        {
            float limit = BuildingToolsPlugin.Instance.UndoDistance.Value;
            Vector3 position = player.transform.position;
            bool isClose = job.Pieces.Concat(job.ReplacedPieces.Select(replaced => replaced.Placement))
                .Any(planned => Vector3.Distance(planned.Position, position) <= limit);
            return isClose ? null : TooFarAway;
        }

        private static string FindRemovalProblem(List<ZDOID> ids)
        {
            List<GameObject> pieces = ids.ConvertAll(id => ZNetScene.instance.FindInstance(id));
            if (pieces.Exists(piece => piece == null))
            {
                return TooFarAway;
            }

            if (pieces.Exists(HasStoredItems))
            {
                return "Empty the chests first";
            }

            // Such as a boat with somebody on board.
            if (pieces.Exists(piece => piece.GetComponent<Piece>()?.CanBeRemoved() == false))
            {
                return "$msg_cantremovenow";
            }

            return pieces.TrueForAll(piece => PrivateArea.CheckAccess(piece.transform.position)) ? null : "$msg_privatezone";
        }

        private static bool HasStoredItems(GameObject piece)
        {
            Container container = piece.GetComponentInChildren<Container>();
            return container != null && container.GetInventory() != null && container.GetInventory().NrOfItems() > 0;
        }

        public static bool HasStation(Player player, Piece piece)
        {
            return piece.m_craftingStation == null
                || player.NoCostCheat()
                || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench)
                || CraftingStation.HaveBuildStationInRange(piece.m_craftingStation.m_name, player.transform.position) != null;
        }

        private static bool IsCheated(Player player, IReadOnlyList<PlannedPiece> pieces)
        {
            bool usesCheatedItems = pieces.Select(planned => planned.Piece).Distinct()
                .Any(piece => player.GetInventory().ItemCheated(piece.m_resources));
            return (usesCheatedItems || player.NoCostCheat()) && !PlayerProfile.s_bypassCheatChecks;
        }

        private static void CountInStatistics(BuildJob job)
        {
            Game.instance.IncrementPlayerStat(PlayerStatType.Builds, job.Pieces.Count, job.IsCheated);
            foreach (IGrouping<Piece, PlannedPiece> group in job.Pieces.GroupBy(planned => planned.Piece))
            {
                Game.instance.GetPlayerProfile().IncrementStatBuildPiecePlaced(group.Key.m_name, group.Count(), job.IsCheated);
            }
        }

        /// <summary>The game does the same when a bed is removed with the hammer.</summary>
        private static void ForgetSpawnPoint(Bed bed)
        {
            if (bed != null)
            {
                Game.instance.RemoveCustomSpawnPoint(bed.GetSpawnPoint());
            }
        }

        private static bool Exists(ZDOID id) => ZDOMan.instance.GetZDO(id) != null;

        /// <summary>When something went wrong while building, the old pieces stay, so nothing is lost.</summary>
        private static void RemoveWhenComplete(List<ZDOID> ids, bool isComplete)
        {
            if (!isComplete || ZNetScene.instance == null)
            {
                return;
            }

            foreach (GameObject piece in ids.Select(id => ZNetScene.instance.FindInstance(id)).Where(piece => piece != null))
            {
                piece.GetComponent<ZNetView>().ClaimOwnership();

                ForgetSpawnPoint(piece.GetComponent<Bed>());

                // Item stands and the like drop what they hold here. The game does the same for the hammer.
                piece.GetComponent<WearNTear>()?.m_onDestroyed?.Invoke();
                ZNetScene.instance.Destroy(piece);
            }
        }
    }
}

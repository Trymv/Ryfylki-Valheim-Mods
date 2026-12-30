using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>
    /// All thralls who are out with the player of this computer. The town only remembers with whom they are, so they are never made
    /// a second time there, and are back in the town when the player leaves the game.
    /// </summary>
    internal static class Companions
    {
        /// <summary>In metres. Further away, the game soon removes the thrall anyway.</summary>
        public const float FarthestDistance = 80f;

        private const float PortalDistance = 30f;

        /// <summary>The inside of crypts and caves is thousands of metres above the entrance.</summary>
        private const float HeightOfOtherPlaces = 500f;
        private const float SecondsBetweenChecks = 0.5f;

        private static readonly List<Companion> s_all = new List<Companion>();
        private static bool s_wasTeleporting;
        private static float s_nextCheck;

        public static IReadOnlyList<Companion> All => s_all;

        public static Companion Find(long settlerId) => s_all.Find(companion => companion.SettlerId == settlerId);

        /// <summary>Whether the thrall is out with somebody who is in the game now.</summary>
        public static bool IsOut(SettlerRecord settler) => settler.CompanionOf != 0L && (IsOwn(settler) ? Find(settler.Id) != null : IsOnline(settler.CompanionOf));

        public static bool IsOwn(SettlerRecord settler) => settler.CompanionOf == ZDOMan.GetSessionID();

        /// <returns>Why the player cannot give orders to this thrall now, or null.</returns>
        public static string OrderProblem(SettlerRecord settler)
        {
            if (!settler.IsAlive)
            {
                return "Dead";
            }

            if (IsOut(settler) && !IsOwn(settler))
            {
                return "Out with another player";
            }

            SettlerBody body = SettlerBody.Of(settler.Id);
            return body == null || DistanceTo(body) > FarthestDistance ? "Too far away to hear you" : null;
        }

        public static void Follow(ITown town, long tableId, long settlerId) => GetOrAdd(town, tableId, settlerId)?.Follow();

        public static void Order(ITown town, long tableId, long settlerId, ThrallOrder order) => GetOrAdd(town, tableId, settlerId)?.Obey(order);

        /// <summary>Back to the town. One that is far from it is simply there the next time the town is loaded.</summary>
        /// <param name="message">Null for none.</param>
        public static void End(Companion companion, string message)
        {
            s_all.Remove(companion);
            SettlerBody body = companion.Body;
            CartPulling.Forget(companion);
            ITown town = companion.Town;
            SettlerRecord settler = town?.Record.Find(companion.SettlerId);
            if (settler != null)
            {
                settler.CompanionOf = 0L;
                town.Save();
            }

            if (body != null && !body.IsFallen && !(town is CommanderTable))
            {
                body.TakeOver();
                body.Leave();
            }

            if (message != null && settler != null && Player.m_localPlayer != null)
            {
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{settler.Name} {message}");
            }
        }

        /// <summary>For each computer: thralls that nobody is out with any more belong to the town again.</summary>
        public static void ForgetGone(CommanderTable table)
        {
            List<SettlerRecord> gone = table.Record.Settlers.Where(settler => settler.CompanionOf != 0L && !IsOut(settler) && (IsOwn(settler) || table.IsOwner)).ToList();
            if (gone.Count > 0)
            {
                gone.ForEach(settler => settler.CompanionOf = 0L);
                table.Save();
            }
        }

        /// <param name="player">Null while there is none, such as after dying.</param>
        public static void Update(Player player)
        {
            if (player == null || player.IsDead())
            {
                s_wasTeleporting = false;
                s_all.ToList().ForEach(companion => End(companion, null));
                return;
            }

            bool isTeleporting = player.IsTeleporting();
            if (isTeleporting && !s_wasTeleporting)
            {
                s_all.ForEach(companion => companion.ComesAlong = !companion.IsStaying && companion.Boat == null && companion.Body != null && DistanceTo(companion.Body) < PortalDistance);
            }
            else if (!isTeleporting && s_wasTeleporting)
            {
                s_all.Where(companion => companion.ComesAlong).ToList().ForEach(companion => Bring(companion, player));
            }

            s_wasTeleporting = isTeleporting;
            if (!isTeleporting)
            {
                Formation.Update(player);
            }

            if (!isTeleporting && Time.time >= s_nextCheck)
            {
                s_nextCheck = Time.time + SecondsBetweenChecks;
                s_all.ToList().ForEach(companion => Check(companion, player));
            }
        }

        /// <summary>At the side of the player, or in the same place when there is a wall.</summary>
        public static Vector3 PlaceBeside(Player player)
        {
            const float sideStep = 1.5f;
            Vector3 middle = player.GetCenterPoint();
            Vector3 side = player.transform.right;
            bool isBlocked = Physics.Raycast(middle, side, sideStep + 0.5f, LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle"));
            return player.transform.position + (isBlocked ? Vector3.zero : side * sideStep) + Vector3.up * 0.3f;
        }

        private static float DistanceTo(SettlerBody body) => Utils.DistanceXZ(body.transform.position, Player.m_localPlayer.transform.position);

        private static bool IsOnline(long session) => ZNet.instance.GetPlayerList().Any(player => player.m_characterID.UserID == session);

        private static Companion GetOrAdd(ITown town, long tableId, long settlerId)
        {
            Companion known = Find(settlerId);
            SettlerRecord settler = town.Record.Find(settlerId);
            if (known != null || settler == null || OrderProblem(settler) != null)
            {
                return known;
            }

            Companion made = new Companion(tableId, settlerId);
            s_all.Add(made);
            SettlerBody.Of(settlerId).TakeOver();
            settler.CompanionOf = ZDOMan.GetSessionID();
            town.Save();
            return made;
        }

        private static void Check(Companion companion, Player player)
        {
            SettlerRecord settler = companion.Settler;
            SettlerBody body = companion.Body;
            if (settler == null || !settler.IsAlive || settler.Job != SettlerJob.Thrall || !IsOwn(settler))
            {
                End(companion, null);
                return;
            }

            if (body == null || DistanceTo(body) > FarthestDistance)
            {
                End(companion, "is too far away and goes back to town");
                return;
            }

            body.TakeOver();
            body.Follow(settler);
            companion.HealthShare = body.GetHealthPercentage();
            if (!companion.IsStaying && companion.Boat == null && Mathf.Abs(body.transform.position.y - player.transform.position.y) > HeightOfOtherPlaces)
            {
                body.PutAt(PlaceBeside(player));
            }
        }

        private static void Bring(Companion companion, Player player)
        {
            companion.ComesAlong = false;
            SettlerRecord settler = companion.Settler;
            if (settler == null || !settler.IsAlive)
            {
                return;
            }

            SettlerBody body = companion.Body;
            if (body != null)
            {
                body.TakeOver();
                body.PutAt(PlaceBeside(player));
                return;
            }

            SettlerBody made = SettlerBody.Create(companion.TableId, settler, PlaceBeside(player));
            made.SetHealth(made.GetMaxHealth() * companion.HealthShare);
        }
    }
}

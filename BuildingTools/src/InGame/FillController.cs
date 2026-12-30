using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Shows the preview while the key is held, builds on a click, and reads the keys of the tools.</summary>
    internal sealed class FillController : IDisposable
    {
        private const float SecondsBetweenPlans = 0.15f;
        private const float SecondsBetweenSlowPlans = 0.4f;
        private const int LargeDrawingStep = 5;

        private static readonly AccessTools.FieldRef<Player, GameObject> HeldPieceField =
            AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

        private static readonly AccessTools.FieldRef<Player, GameObject> MarkerField =
            AccessTools.FieldRefAccess<Player, GameObject>("m_placementMarkerInstance");

        private static readonly Func<Player, bool> TakesInput =
            AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "TakeInput"));

        private readonly BuildingToolsPlugin _plugin;
        private readonly FillPreview _preview = new FillPreview();
        private readonly BuildRunner _runner;
        private readonly ScrollWheel _scrollWheel = new ScrollWheel();
        private readonly RoofStyleMenu _roofMenu = new RoofStyleMenu();
        private readonly GuiPainter _painter = new GuiPainter();
        private readonly RoomDrawer _roomDrawer = new RoomDrawer();
        private readonly ChimneyDrawer _chimneyDrawer = new ChimneyDrawer();
        private readonly RoomCopier _roomCopier = new RoomCopier();
        private readonly Adjustment _adjustment = new Adjustment();
        private readonly MoveKey _moveKey = new MoveKey();
        private readonly ToolPicker _tools;
        private float _nextPlanTime;
        private string _label = string.Empty;
        private string _lastPieceName;
        private Piece _lastTarget;
        private string _lastLoggedProblem;
        private bool _isActive;
        private bool _isDrawing;
        private bool _isDoorTurned;
        private int _drawingEndedFrame = -1;
        private int _scrollSteps;
        private int _paidFrame = -1;
        private GameObject _hiddenPiece;
        private PlannedPiece _doorInWall;

        public FillController(BuildingToolsPlugin plugin, BuildRunner runner)
        {
            _plugin = plugin;
            _runner = runner;
            _tools = new ToolPicker(plugin);
        }

        /// <summary>False while the player writes in the chat or has a menu open.</summary>
        public static bool CanTakeInput(Player player) => TakesInput(player);

        public void Dispose()
        {
            ShowHeldPiece();
            _preview.Dispose();
            _roofMenu.Dispose();
        }

        /// <summary>True in the frame when a tool has built and paid for everything, so the game must not take materials as well.</summary>
        public bool HasJustPaid => _paidFrame == Time.frameCount;

        /// <summary>True while a tool is in use that shows something else than the ghost piece.</summary>
        public bool IsActive => _isActive;

        /// <summary>What precise rotation changes while a room is drawn. Null at all other times.</summary>
        public Adjustment Adjustable => _isActive && IsRoomDrawn ? _adjustment : null;

        /// <summary>True while a room or chimney can still be snapped to something.</summary>
        public bool IsUsingSnapKeys => _isActive
            && ((IsRoomDrawn && !_roomDrawer.HasStarted) || (_tools.Current == BuildTool.Chimney && !_chimneyDrawer.HasStarted));

        private bool IsChangingRoomSize => _isActive && IsRoomDrawn && _roomDrawer.HasStarted;

        private bool IsChangingChimneySize => _isActive && _tools.Current == BuildTool.Chimney && _chimneyDrawer.HasStarted;

        private bool IsRoomDrawn => _tools.Current == BuildTool.DrawRoom || _tools.Current == BuildTool.DrawCircle;

        public bool IsTakenFromGame(string buttonName) => _moveKey.IsTakenFromGame(buttonName, IsChangingRoomSize || IsChangingChimneySize);

        /// <summary>Call when the game itself has turned the held piece.</summary>
        public void ForgetWheel() => _scrollWheel.Release();

        public void HandleUndoKeys()
        {
            Player player = Player.m_localPlayer;
            if (player == null || _runner.IsBuilding || !IsPressingUndo(player) || !CanTakeInput(player))
            {
                return;
            }

            string message = HoePieces.IsHoldingHoeOrCultivator(player) ? _plugin.Hoe.UndoOrRedo(player, HeldKeys.IsShiftHeld) : UndoOrRedoBuild(player);
            _nextPlanTime = 0f;
            player.Message(MessageHud.MessageType.Center, message);
            if (_plugin.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"{(HeldKeys.IsShiftHeld ? "Redo" : "Undo")}: {message.Replace('\n', '|')}");
            }
        }

        private string UndoOrRedoBuild(Player player) => HeldKeys.IsShiftHeld ? _runner.Redo(player) : _runner.Undo(player);

        /// <summary>True while drawing, and in the frame when Escape ended it, so Escape does not open the game's menu.</summary>
        public bool IsUsingEscape => (_isActive && _isDrawing) || _drawingEndedFrame == Time.frameCount;

        /// <summary>True while the wheel belongs to a tool and should not zoom the camera.</summary>
        public bool IsUsingWheel(Player player) => _isActive && player == Player.m_localPlayer;

        public bool IsPressingUndo(Player player)
        {
            return player == Player.m_localPlayer
                && _plugin.HasUndo.Value
                && player.InPlaceMode()
                && ZInput.GetKey(_plugin.SimKey.Value, false)
                && ZInput.GetKeyDown(_plugin.UndoKey.Value, false);
        }

        public void UpdatePreview()
        {
            Player player = Player.m_localPlayer;
            _isActive = player != null && !_runner.IsBuilding && ShouldReplaceNormalPlacement(player);
            if (!_isActive)
            {
                StopPreview();
                return;
            }

            if (_isDrawing && ZInput.GetKeyDown(KeyCode.Escape, false) && !_plugin.Precise.IsUsingEscape && CanTakeInput(player))
            {
                StopDrawing();
                return;
            }

            if (IsReachingFar(player) && CanTakeInput(player))
            {
                ScrollWheel.TurnHiddenPiece(player);
            }

            ReadScrollWheel(player);
            _isDrawing = _tools.IsDrawing;
            if (IsUsingSnapKeys && CanTakeInput(player) && ReadSnapKeys())
            {
                _nextPlanTime = 0f;
            }

            if ((IsChangingRoomSize || IsChangingChimneySize) && CanTakeInput(player) && _moveKey.ReadPress())
            {
                StartMoving();
                _nextPlanTime = 0f;
            }

            Piece target = player.GetHoveringPiece();
            if (Time.unscaledTime >= _nextPlanTime || target != _lastTarget)
            {
                _lastTarget = target;
                bool isSlow = _tools.Current == BuildTool.Swap || (_tools.Current == BuildTool.CopyRoom && !_roomCopier.IsPlacing);
                _nextPlanTime = Time.unscaledTime + (isSlow ? SecondsBetweenSlowPlans : SecondsBetweenPlans);
                ShowPlan(player);
            }
        }

        private bool ReadSnapKeys()
        {
            return _tools.Current == BuildTool.Chimney
                ? _chimneyDrawer.ReadSnapKeys()
                : _roomDrawer.ReadSnapKeys(_tools.Current == BuildTool.DrawCircle);
        }

        private void StartMoving()
        {
            if (IsChangingChimneySize)
            {
                _chimneyDrawer.StartMoving();
            }
            else
            {
                _roomDrawer.StartMoving(_tools.Current == BuildTool.DrawCircle, _adjustment);
            }
        }

        /// <summary>
        /// The held piece would cover the preview, so it is hidden while a tool is in use. A door is shown in the wall
        /// instead, because only the door itself shows on which side the hinges are.
        /// </summary>
        public void PlaceHeldPiece(Player player)
        {
            if (player != Player.m_localPlayer)
            {
                return;
            }

            GameObject heldPiece = HeldPieceField(player);
            bool isToolInUse = _isActive && heldPiece != null;
            bool isDoorShown = isToolInUse && _doorInWall != null;
            if (isDoorShown)
            {
                heldPiece.SetActive(true);
                heldPiece.transform.SetPositionAndRotation(_doorInWall.Position, _doorInWall.Rotation);
            }

            bool isHiddenByTool = isToolInUse && !isDoorShown && !_plugin.IsAlwaysShowingHeldPiece.Value;
            if (isHiddenByTool || (_plugin.Precise.IsForPlacedPiece && heldPiece != null))
            {
                HideHeldPiece(player, heldPiece);
            }
            else
            {
                ShowHeldPiece();
            }

            if (!_isActive && heldPiece != null)
            {
                _plugin.Grid.Snap(player, heldPiece);
                _plugin.Precise.PlaceGhost(player, heldPiece);
            }
        }

        private void HideHeldPiece(Player player, GameObject heldPiece)
        {
            GameObject marker = MarkerField(player);
            if (marker != null)
            {
                marker.SetActive(false);
            }

            if (heldPiece != _hiddenPiece)
            {
                _hiddenPiece = heldPiece;
                SetHidden(heldPiece, true);
            }
        }

        private void ShowHeldPiece()
        {
            if (_hiddenPiece != null)
            {
                SetHidden(_hiddenPiece, false);
            }

            _hiddenPiece = null;
        }

        /// <summary>Switching the piece off would tell the game that nothing can be placed.</summary>
        private static void SetHidden(GameObject heldPiece, bool isHidden)
        {
            foreach (Renderer renderer in heldPiece.GetComponentsInChildren<Renderer>(true))
            {
                renderer.forceRenderingOff = isHidden;
            }
        }

        /// <summary>True while a large tool is aimed further away than the hammer reaches.</summary>
        public bool IsReachingFar(Player player)
        {
            return _isActive && player == Player.m_localPlayer && HeldPieceField(player) != null && !HeldPieceField(player).activeInHierarchy;
        }

        public void DrawLabel()
        {
            if (!_isActive)
            {
                return;
            }

            if (HeldKeys.IsBuildKeyHeld && !_plugin.Precise.IsOn)
            {
                _tools.Draw();
            }

            if (_isDrawing)
            {
                _painter.DrawMode("Draw mode", IsRoomDrawn);
            }

            if (IsChoosingRoof(ShapeInHand(Player.m_localPlayer)))
            {
                _roofMenu.Draw(_plugin.RoofStyle.Value);
            }

            if (_label.Length > 0)
            {
                _painter.ShadowedText(new Rect(Screen.width * 0.15f, Screen.height * 0.56f, Screen.width * 0.7f, Screen.height * 0.2f), _label, 20);
            }
        }

        /// <summary>True while the key is held with a piece in hand that has a tool.</summary>
        public bool ShouldReplaceNormalPlacement(Player player)
        {
            if (player != Player.m_localPlayer || !player.InPlaceMode() || Hud.IsPieceSelectionVisible())
            {
                return false;
            }

            GameObject heldPiece = HeldPieceField(player);
            bool isToolKeyHeld = HeldKeys.IsBuildKeyHeld && !_plugin.Precise.IsOn;
            if (heldPiece == null || !(isToolKeyHeld || _isDrawing))
            {
                return false;
            }

            RememberHeldPiece(heldPiece);

            // The game hides the held piece when the player looks too far away for the hammer. Large tools reach further.
            BuildTool? tool = _tools.Current;
            return tool.HasValue && HoePieces.ToolInHand(player) == null && (heldPiece.activeInHierarchy || _tools.IsDrawing || tool == BuildTool.CopyRoom || IsWallAimedAtDoor(player, heldPiece))
                && (isToolKeyHeld || _tools.IsDrawing);
        }

        /// <summary>The game shows no ghost piece on the part of a door that moves, but the gaps around the door can still be filled.</summary>
        private static bool IsWallAimedAtDoor(Player player, GameObject heldPiece)
        {
            Piece target = player.GetHoveringPiece();
            return target != null
                && PieceShapeCatalog.ShapeOf(heldPiece).Wall != null
                && PieceShapeCatalog.ShapeOf(target.gameObject).Wall?.IsDoor == true;
        }

        /// <summary>Returns true when the held piece was built, so the game uses stamina and the hammer.</summary>
        public bool TryFill(Player player, Piece piece)
        {
            if (_runner.IsBuilding)
            {
                return false;
            }

            BuildPlan plan = CreatePlan(player, piece);
            if (plan.OnClick != null)
            {
                plan.OnClick();
                _nextPlanTime = 0f;
                return false;
            }

            string problem = plan.Problem ?? BuildRunner.FindProblem(player, plan, BuildRunner.BalanceOf(player, plan));
            LogResult(piece, plan, problem);
            if (problem != null)
            {
                player.Message(MessageHud.MessageType.Center, problem);
                return false;
            }

            bool hasHeldPiece = plan.Pieces.Any(planned => planned.Piece == piece);
            _runner.Build(player, plan);
            _paidFrame = hasHeldPiece ? Time.frameCount : _paidFrame;
            ResetDrawing();
            ForgetDoorMoves();
            _nextPlanTime = 0f;
            return hasHeldPiece;
        }

        /// <summary>The next door is often the other half of a double door, which is turned by itself.</summary>
        private void ForgetDoorMoves()
        {
            if (_tools.Current == BuildTool.InsertDoor)
            {
                _isDoorTurned = false;
                _scrollSteps = 0;
            }
        }

        private static PieceShape ShapeInHand(Player player) => PieceShapeCatalog.ShapeOf(HeldPieceField(player));

        private void StopDrawing()
        {
            _drawingEndedFrame = Time.frameCount;
            _tools.ChooseFirst();
            _isActive = false;
            StopPreview();
        }

        private void StopPreview()
        {
            // While pieces are being built, or the build menu is open, drawing only pauses.
            Player player = Player.m_localPlayer;
            bool isPaused = _isDrawing && _tools.IsDrawing && player != null && player.InPlaceMode()
                && (_runner.IsBuilding || Hud.IsPieceSelectionVisible() || HeldPieceField(player) == null);
            _isDrawing = isPaused;
            if (!isPaused)
            {
                _roomDrawer.ForgetSnapPoint();
                _chimneyDrawer.ForgetSnapPoint();
            }

            _doorInWall = null;
            _preview.Hide();
            _label = string.Empty;
            _nextPlanTime = 0f;
            _scrollWheel.Release();
            ResetDrawing();
        }

        private void RememberHeldPiece(GameObject heldPiece)
        {
            if (heldPiece.name == _lastPieceName)
            {
                return;
            }

            // Turning a row of stones should not shift the next row of wooden walls.
            _lastPieceName = heldPiece.name;
            _scrollSteps = 0;
            _isDoorTurned = false;
            ResetDrawing();
            _tools.HoldPiece(PieceShapeCatalog.ShapeOf(heldPiece));
        }

        private void ResetDrawing()
        {
            _roomDrawer.Reset();
            _chimneyDrawer.Reset();
            _plugin.Precise.Stop(_adjustment);
        }

        private void ForgetSteps()
        {
            _scrollSteps = 0;
            _nextPlanTime = 0f;
            ResetDrawing();
            _roomDrawer.ForgetSnapPoint();
            _chimneyDrawer.ForgetSnapPoint();
            _roomCopier.Reset();
        }

        private bool IsChoosingRoof(PieceShape shape) => shape.Roof != null && _tools.Current == BuildTool.Fill;

        /// <summary>Tells whether the wheel changes the plan instead of turning the held piece.</summary>
        private bool IsUsingScrollWheel(PieceShape shape)
        {
            switch (_tools.Current)
            {
                case BuildTool.Fill:
                    return shape.Wall != null || shape.Roof != null;
                case BuildTool.Swap:
                case BuildTool.Foundation:
                    return shape.Wall != null;
                case BuildTool.InsertDoor:
                    return true;
                case BuildTool.CopyRoom:
                    return _roomCopier.IsPlacing;
                case BuildTool.DrawRoom:
                case BuildTool.DrawCircle:
                    return _roomDrawer.HasStarted || HeldKeys.IsShiftHeld || IsChoosingEvenSides(shape);
                case BuildTool.Chimney:
                    return _chimneyDrawer.HasStarted;
                default:
                    return false;
            }
        }

        private bool IsChoosingEvenSides(PieceShape shape)
        {
            return HeldKeys.IsControlHeld && _tools.Current == BuildTool.DrawRoom && shape.Wall != null && RoomDrawer.CanBeEven(shape.Wall);
        }

        private void ReadScrollWheel(Player player)
        {
            if (_plugin.Precise.IsAdjusting(_adjustment))
            {
                int turnSteps = _scrollWheel.ReadSteps(player);
                _nextPlanTime = turnSteps == 0 ? _nextPlanTime : 0f;
                _plugin.Precise.Use(turnSteps);
                return;
            }

            PieceShape shape = ShapeInHand(player);
            bool isChoosingTool = HeldKeys.IsControlHeld && HeldKeys.IsBuildKeyHeld;
            if (!isChoosingTool && !IsUsingScrollWheel(shape))
            {
                _scrollWheel.Release();
                return;
            }

            int steps = _scrollWheel.ReadSteps(player);
            if (steps == 0)
            {
                return;
            }

            _nextPlanTime = 0f;
            if (isChoosingTool)
            {
                _plugin.Crouching.OnWheelUsed();
                _tools.Move(steps);
                ForgetSteps();
            }
            else if (_tools.Current == BuildTool.Chimney)
            {
                ChangeChimney(shape, steps);
            }
            else if (IsChoosingEvenSides(shape))
            {
                _plugin.Crouching.OnWheelUsed();
                _roomDrawer.ChangeEvenSides(steps);
            }
            else if (_tools.IsDrawing && !_roomDrawer.HasStarted)
            {
                _roomDrawer.ChangeHeight(steps);
            }
            else if (_tools.IsDrawing)
            {
                _roomDrawer.ChangeSize(HeldKeys.IsShiftHeld ? steps * LargeDrawingStep : steps, _adjustment);
            }
            else if (HeldKeys.IsShiftHeld)
            {
                UseWheelWithShift(shape, steps);
            }
            else
            {
                _scrollSteps += steps;
            }
        }

        private void ChangeChimney(PieceShape shape, int steps)
        {
            if (HeldKeys.IsShiftHeld)
            {
                _chimneyDrawer.ChangeOpening(shape.Wall, steps);
            }
            else
            {
                _chimneyDrawer.ChangeSize(steps);
            }
        }

        private void UseWheelWithShift(PieceShape shape, int steps)
        {
            if (IsChoosingRoof(shape))
            {
                _plugin.RoofStyle.Value = RoofStyleMenu.StyleAfter(_plugin.RoofStyle.Value, steps);
                _scrollSteps = 0;
            }
            else if (_tools.Current == BuildTool.CopyRoom)
            {
                _roomCopier.ChangeHeight(steps);
            }
            else if (_tools.Current == BuildTool.InsertDoor)
            {
                _isDoorTurned = !_isDoorTurned;
            }
            else
            {
                _scrollSteps += steps;
            }
        }

        private BuildPlan CreatePlan(Player player, Piece piece)
        {
            GameObject heldPiece = HeldPieceField(player);
            Piece target = player.GetHoveringPiece();
            FillRequest request = new FillRequest
            {
                Player = player,
                HeldPiece = heldPiece.transform,
                HeldShape = PieceShapeCatalog.ShapeOf(heldPiece),
                TargetPiece = BuildingSite.IsStanding(target) ? target : null,
                RoofStyle = _plugin.RoofStyle.Value,
                ScrollSteps = _scrollSteps,
                TurnDegrees = ScrollWheel.TurnDegreesOf(player)
            };
            BuildPlan plan = CreatePlan(request);
            foreach (PlannedPiece planned in plan.Pieces.Where(planned => planned.Piece == null))
            {
                planned.Piece = piece;
            }

            return plan;
        }

        private BuildPlan CreatePlan(FillRequest request)
        {
            switch (_tools.Current)
            {
                case BuildTool.Swap:
                    return PieceSwapper.Plan(request);
                case BuildTool.InsertDoor:
                    return DoorPlacer.Plan(request, _isDoorTurned);
                case BuildTool.Remove:
                    return PieceRemover.Plan(request);
                case BuildTool.PolesUp:
                    return PoleExtender.PlanUp(request);
                case BuildTool.DrawRoom:
                case BuildTool.DrawCircle:
                    return _roomDrawer.Plan(request, _tools.Current == BuildTool.DrawCircle, _adjustment);
                case BuildTool.Chimney:
                    return _chimneyDrawer.Plan(request);
                case BuildTool.Foundation:
                    return Foundation.Plan(request);
                case BuildTool.Supports:
                    return SupportPlanner.Plan(request);
                case BuildTool.CopyRoom:
                    return HeldKeys.IsShiftHeld && !_roomCopier.IsPlacing ? PlanLastCopy(request.Player) : _roomCopier.Plan(request);
                default:
                    return PlanFill(request);
            }
        }

        private BuildPlan PlanLastCopy(Player player)
        {
            return BuildPlan.Step("Click to place the last copy", () =>
                player.Message(MessageHud.MessageType.TopLeft, _roomCopier.PlaceLastCopy()));
        }

        private static BuildPlan PlanFill(FillRequest request)
        {
            if (request.HeldShape.Floor != null)
            {
                return FloorFiller.Plan(request);
            }

            if (request.HeldShape.Pole != null)
            {
                return PoleExtender.Plan(request);
            }

            return request.HeldShape.Roof != null ? RoofFiller.Plan(request) : WallStacker.Plan(request);
        }

        private void ShowPlan(Player player)
        {
            BuildPlan plan = CreatePlan(player, player.GetSelectedPiece());
            MaterialBalance balance = BuildRunner.BalanceOf(player, plan);
            string problem = plan.Problem ?? BuildRunner.FindProblem(player, plan, balance);
            _doorInWall = _tools.Current == BuildTool.InsertDoor ? plan.Pieces.FirstOrDefault() : null;
            _preview.Show(plan.Faces, KindOf(plan, problem), plan.FacesFrame);
            LogNewProblem(problem);
            _label = problem == null ? Describe(player, plan, balance) : Localization.instance.Localize(problem);
        }

        private static PreviewKind KindOf(BuildPlan plan, string problem)
        {
            if (problem != null)
            {
                return PreviewKind.Refused;
            }

            if (plan.ReplacedPieces.Count == 0 || plan.IsMakingOpenings)
            {
                return PreviewKind.Build;
            }

            return plan.Pieces.Count == 0 ? PreviewKind.Remove : PreviewKind.Swap;
        }

        /// <summary>Most players do not click on a red preview, so the reason would never reach the log otherwise.</summary>
        private void LogNewProblem(string problem)
        {
            if (problem != _lastLoggedProblem && problem != null && _plugin.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"{_tools.Current} with {_lastPieceName} refused: {problem}");
            }

            _lastLoggedProblem = problem;
        }

        private string Describe(Player player, BuildPlan plan, MaterialBalance balance)
        {
            string note = plan.Note == null ? string.Empty : plan.Note + "\n";
            if (plan.OnClick != null)
            {
                return note;
            }

            if (plan.Pieces.Count == 0)
            {
                return $"{note}Removes {plan.ReplacedPieces.Count} pieces, {balance.Describe(player)}";
            }

            if (plan.IsMakingOpenings)
            {
                return $"{note}{plan.Pieces.Count} pieces, with a hole through {plan.ReplacedPieces.Count} that stand here, {balance.Describe(player)}";
            }

            string count = plan.ReplacedPieces.Count > 0
                ? $"Swaps {plan.ReplacedPieces.Count} pieces for {plan.Pieces.Count}"
                : $"{plan.Pieces.Count} pieces";
            return $"{note}{count}, {balance.Describe(player)}{DescribeShift(player)}";
        }

        /// <summary>Tells that a row of walls is shifted, because that is why some walls are cut.</summary>
        private string DescribeShift(Player player)
        {
            int step = (int)Mathf.Repeat(_scrollSteps, WallRowLayout.StepsPerPiece);
            bool isShifted = step != 0 && _tools.Current != BuildTool.CopyRoom && _tools.Current != BuildTool.InsertDoor && ShapeInHand(player).Wall != null;
            return isShifted ? $"\nRow shifted {step}/{WallRowLayout.StepsPerPiece} of a piece (scroll to change)" : string.Empty;
        }

        private void LogResult(Piece piece, BuildPlan plan, string problem)
        {
            if (_plugin.IsLoggingDetails.Value)
            {
                int cutCount = plan.Pieces.Count(planned => planned.SavedShape != null);
                BuildingToolsPlugin.Log.LogInfo(
                    $"{_tools.Current} with {piece.name}: {plan.Pieces.Count} pieces, {cutCount} cut, replaces {plan.ReplacedPieces.Count}, "
                    + $"scrolled {_scrollSteps}, roof style {_plugin.RoofStyle.Value}, problem: {problem ?? "none"}, note: {plan.Note?.Replace('\n', '|')}");
            }
        }
    }
}

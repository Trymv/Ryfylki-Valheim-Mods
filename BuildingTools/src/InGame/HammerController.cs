using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal enum HammerTool
    {
        Repair,
        CopySquare,
        CopyCircle,
        Paste
    }

    /// <summary>
    /// The menu of the hammer when no piece is chosen. The game then has no ghost piece, so this reads the wheel and
    /// the clicks in its own way.
    /// </summary>
    internal sealed class HammerController : IDisposable
    {
        private const float SecondsBetweenPlans = 0.1f;
        private const float SecondsBetweenSelections = 0.4f;

        // The same as in the game, so a touchpad does not scroll many steps at once.
        private const float WheelThreshold = 0.1f;

        private const KeyCode CornerButton = KeyCode.Mouse1;

        private static readonly string[] ToolNames = { "Repair", "Copy selection square", "Copy selection circle", "Paste last selection" };

        private readonly BuildingToolsPlugin _plugin;
        private readonly BuildRunner _runner;
        private readonly AreaCopier _areaCopier = new AreaCopier();
        private readonly MoveKey _moveKey = new MoveKey();
        private readonly SnapChoice _snapChoice = new SnapChoice();
        private readonly Adjustment _adjustment = new Adjustment();
        private readonly FillPreview _boxPreview = new FillPreview();
        private readonly FillPreview _piecePreview = new FillPreview();
        private readonly FillPreview _sidePreview = new FillPreview();
        private readonly CornerAxes _cornerAxes = new CornerAxes();
        private readonly GuiPainter _painter = new GuiPainter();
        private HammerTool _tool = HammerTool.Repair;
        private bool _isHoldingHammer;
        private int _escapedFrame = -1;
        private float _nextPlanTime;
        private float _wheel;
        private int _pasteTurnSteps;
        private float _pasteHeight;
        private bool _isOnlyCornerShown;
        private Vector3? _shownCorner;
        private IReadOnlyList<PreviewFace> _markerFaces;
        private IReadOnlyList<PreviewFace> _cornerFaces;
        private string _label = string.Empty;

        public HammerController(BuildingToolsPlugin plugin, BuildRunner runner)
        {
            _plugin = plugin;
            _runner = runner;
        }

        /// <summary>What precise rotation changes, or null when only repairing.</summary>
        public Adjustment Adjustable => IsToolInUse ? _adjustment : null;

        /// <summary>True while copying or pasting, and in the frame when Escape ended it, so Escape does not open the game's menu.</summary>
        public bool IsUsingEscape => IsToolInUse || _escapedFrame == Time.frameCount;

        public bool IsUsingSnapKeys => IsToolInUse && _tool == HammerTool.Paste;

        private bool IsChangingSize => IsToolInUse && _tool != HammerTool.Paste && _areaCopier.HasStarted;

        private bool IsToolInUse => _isHoldingHammer && _tool != HammerTool.Repair;

        private bool IsMenuOpen => _isHoldingHammer && HeldKeys.IsBuildKeyHeld && !_plugin.Rotating.IsOn;

        public void Dispose()
        {
            _boxPreview.Dispose();
            _piecePreview.Dispose();
            _sidePreview.Dispose();
            _cornerAxes.Dispose();
        }

        public bool IsUsingWheel(Player player)
        {
            return player == Player.m_localPlayer && (IsToolInUse || (IsMenuOpen && HeldKeys.IsControlHeld));
        }

        /// <summary>While the size of the box is changed, right-click must not open the build menu, and M not the map.</summary>
        public bool IsTakenFromGame(string buttonName)
        {
            return (buttonName == "BuildMenu" && IsChangingSize && ZInput.GetKey(CornerButton, false))
                || _moveKey.IsTakenFromGame(buttonName, IsChangingSize);
        }

        /// <summary>True when the hammer is in hand and no piece is chosen.</summary>
        public bool IsHoldingRepairHammer(Player player)
        {
            Piece selected = player.InPlaceMode() && !HoePieces.IsHoldingHoe(player) ? player.GetSelectedPiece() : null;
            return selected != null && selected.m_repairPiece;
        }

        /// <summary>Returns false when the game should repair as normal.</summary>
        public bool TryClick(Player player)
        {
            if (player != Player.m_localPlayer || !IsToolInUse)
            {
                return false;
            }

            if (!_runner.IsBuilding)
            {
                Click(player);
            }

            return true;
        }

        public void UpdatePreview()
        {
            Player player = Player.m_localPlayer;
            if (player == null || !_plugin.HasHammerMenu.Value || !IsHoldingRepairHammer(player))
            {
                Choose(HammerTool.Repair);
                _isHoldingHammer = false;
                return;
            }

            _isHoldingHammer = !Hud.IsPieceSelectionVisible();
            if (!_isHoldingHammer || _runner.IsBuilding)
            {
                HidePreview();
                return;
            }

            if (FillController.CanTakeInput(player))
            {
                ReadKeys();
            }

            if (_tool == HammerTool.Repair)
            {
                HidePreview();
                return;
            }

            if (_tool != HammerTool.Paste)
            {
                _areaCopier.Aim(_adjustment, _sidePreview, _cornerAxes);
            }

            if (Time.unscaledTime >= _nextPlanTime)
            {
                _nextPlanTime = Time.unscaledTime + (IsChangingSize ? SecondsBetweenSelections : SecondsBetweenPlans);
                ShowPlan(player);
            }
        }

        public void Draw()
        {
            if (!_isHoldingHammer)
            {
                return;
            }

            if (IsMenuOpen)
            {
                _painter.DrawMenu(ToolNames, (int)_tool);
            }

            if (IsToolInUse)
            {
                _painter.DrawMode(_tool == HammerTool.Paste ? "Paste mode" : "Copy mode", true);
                _painter.ShadowedText(new Rect(Screen.width * 0.15f, Screen.height * 0.56f, Screen.width * 0.7f, Screen.height * 0.25f), $"{_label}\n{_areaCopier.Help}", 20);
            }
        }

        private void ReadKeys()
        {
            if (IsToolInUse && ZInput.GetKeyDown(KeyCode.Escape, false))
            {
                _escapedFrame = Time.frameCount;
                Choose(HammerTool.Repair);
                return;
            }

            if (IsUsingSnapKeys && _plugin.Clipboard.HasCopy)
            {
                ReadCornerKeys();
            }

            if (IsChangingSize)
            {
                ReadSizeKeys();
            }

            int steps = ReadWheel();
            if (steps == 0 || !IsUsingWheel(Player.m_localPlayer))
            {
                return;
            }

            _nextPlanTime = 0f;
            if (HeldKeys.IsControlHeld)
            {
                _plugin.Crouching.OnWheelUsed();
            }

            if (_plugin.Rotating.IsAdjusting(_adjustment))
            {
                _plugin.Rotating.Use(steps);
            }
            else if (IsMenuOpen && HeldKeys.IsControlHeld)
            {
                Choose((HammerTool)(int)Mathf.Repeat((int)_tool - steps, ToolNames.Length));
            }
            else if (_tool == HammerTool.Paste)
            {
                MoveCopy(steps);
            }
            else
            {
                _areaCopier.ReadWheel(steps);
            }
        }

        private void ReadSizeKeys()
        {
            if (_moveKey.ReadPress())
            {
                _nextPlanTime = 0f;
                _areaCopier.StartMoving(_adjustment);
            }
            else if (ZInput.GetKeyDown(CornerButton, false))
            {
                _areaCopier.ChooseCorner(_adjustment);
            }
        }

        private void ReadCornerKeys()
        {
            if (ZInput.GetKeyDown(_plugin.CornerKey.Value, false))
            {
                _isOnlyCornerShown = !_isOnlyCornerShown;
                _nextPlanTime = 0f;
                if (!_snapChoice.Index.HasValue)
                {
                    _snapChoice.ChooseFirst();
                }
            }

            if (_snapChoice.ReadKeys(_plugin.Clipboard.Corners().Count, !_isOnlyCornerShown))
            {
                _nextPlanTime = 0f;
            }
        }

        private int ReadWheel()
        {
            _wheel += ZInput.GetMouseScrollWheel();
            if (Mathf.Abs(_wheel) <= WheelThreshold)
            {
                return 0;
            }

            int step = Math.Sign(_wheel);
            _wheel = 0f;
            return step;
        }

        private void MoveCopy(int steps)
        {
            if (HeldKeys.IsShiftHeld)
            {
                _pasteHeight += steps * CopyClipboard.MetresPerStep;
            }
            else
            {
                _pasteTurnSteps += steps;
            }
        }

        private void Choose(HammerTool tool)
        {
            if (tool == _tool)
            {
                return;
            }

            _tool = tool;
            _pasteTurnSteps = 0;
            _pasteHeight = 0f;
            _isOnlyCornerShown = false;
            _shownCorner = null;
            _snapChoice.Reset();
            _areaCopier.Reset();
            _plugin.Rotating.Stop(_adjustment);
            HidePreview();
        }

        private void HidePreview()
        {
            _boxPreview.Hide();
            _piecePreview.Hide();
            _sidePreview.Hide();
            _cornerAxes.Hide();
            _label = string.Empty;
            _nextPlanTime = 0f;
        }

        private void Click(Player player)
        {
            BuildPlan plan = CreatePlan(player, out _);
            _nextPlanTime = 0f;
            if (plan.OnClick != null)
            {
                plan.OnClick();
                return;
            }

            string problem = plan.Problem ?? BuildRunner.FindProblem(player, plan, BuildRunner.BalanceOf(player, plan));
            if (_plugin.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"{_tool}: {plan.Pieces.Count} pieces, problem: {problem?.Replace('\n', '|') ?? "none"}");
            }

            if (problem != null)
            {
                player.Message(MessageHud.MessageType.Center, problem);
                return;
            }

            _runner.Build(player, plan, null);
        }

        private BuildPlan CreatePlan(Player player, out IReadOnlyList<PreviewFace> boxFaces)
        {
            if (_tool != HammerTool.Paste)
            {
                return _areaCopier.Plan(player, _tool == HammerTool.CopyCircle, _adjustment, () => OnCopied(player), out boxFaces);
            }

            boxFaces = new List<PreviewFace>();
            if (!_plugin.Clipboard.HasCopy)
            {
                return BuildPlan.Refused("Nothing has been copied yet");
            }

            Vector3? corner = null;
            if (_snapChoice.Index.HasValue)
            {
                corner = _plugin.Clipboard.Corners()[_snapChoice.Index.Value];
                RememberFacesAt(corner.Value);
                boxFaces = _markerFaces;
            }

            return _plugin.Clipboard.PlanPlacing(_pasteTurnSteps * CopyClipboard.DegreesPerStep, _pasteHeight, _adjustment,
                $"Click to paste\nScroll: turn, Shift + scroll: up and down ({_pasteHeight:+0.##;-0.##;0} m)\n{DescribeSnapping()}", corner);
        }

        /// <summary>The same lists as long as the corner is the same, so the preview only has to move.</summary>
        private void RememberFacesAt(Vector3 corner)
        {
            if (_shownCorner != corner)
            {
                _shownCorner = corner;
                _markerFaces = PreviewFaces.ForMarker(corner).ToList();
                _cornerFaces = _plugin.Clipboard.FacesAt(corner);
            }
        }

        private string DescribeSnapping()
        {
            KeyCode cornerKey = _plugin.CornerKey.Value;
            if (!_snapChoice.Index.HasValue)
            {
                return $"Snapping off (Q / E: hold it by a corner, {cornerKey}: show only the corner)";
            }

            string corner = $"Corner {_snapChoice.Index.Value + 1} of {_plugin.Clipboard.Corners().Count} snaps (Q / E: change)";
            return $"{corner}, {cornerKey}: show {(_isOnlyCornerShown ? "everything" : "only the corner")}";
        }

        private void OnCopied(Player player)
        {
            player.Message(MessageHud.MessageType.TopLeft, "Copied. Click where you want to paste it.");
            Choose(HammerTool.Paste);
        }

        private void ShowPlan(Player player)
        {
            BuildPlan plan = CreatePlan(player, out IReadOnlyList<PreviewFace> boxFaces);
            MaterialBalance balance = BuildRunner.BalanceOf(player, plan);
            string problem = plan.Problem ?? BuildRunner.FindProblem(player, plan, balance);
            bool isPasting = _tool == HammerTool.Paste;
            _boxPreview.Show(plan.FacesFrame.HasValue || !isPasting ? boxFaces : new List<PreviewFace>(),
                isPasting ? PreviewKind.Swap : PreviewKind.Selection, plan.FacesFrame);
            _piecePreview.Show(isPasting && _isOnlyCornerShown && plan.FacesFrame.HasValue ? _cornerFaces : plan.Faces, problem == null ? PreviewKind.Build : PreviewKind.Refused, plan.FacesFrame);
            string cost = plan.Pieces.Any() ? $"\n{plan.Pieces.Count} pieces, {balance.Describe(player)}" : string.Empty;
            _label = problem == null ? plan.Note + cost : Localization.instance.Localize(problem);
        }
    }
}

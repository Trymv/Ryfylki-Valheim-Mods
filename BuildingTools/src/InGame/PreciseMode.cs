using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal enum PreciseTool
    {
        Rotate,
        Move
    }

    /// <summary>
    /// A mode for turning or moving one thing in small steps with the scroll wheel: the ghost piece, a built piece, or
    /// what a tool is drawing or placing. One key switches between turning and moving, and Escape ends it.
    /// </summary>
    internal sealed class PreciseMode : IDisposable
    {
        private const float SecondsWheelLightsUp = 0.15f;

        private static readonly float[] RotationSteps = { 0.5f, 1f, 2f, 5f, 10f, 15f, 22.5f, 45f, 90f };
        private static readonly float[] MoveSteps = { 0.01f, 0.02f, 0.05f, 0.1f, 0.25f, 0.5f, 1f, 2f };
        private static readonly string[] TabNames = { "Precise rotation", "Precise moving" };

        private readonly BuildingToolsPlugin _plugin;
        private readonly ScrollWheel _gameWheel = new ScrollWheel();
        private readonly WheelReader _wheel = new WheelReader();
        private readonly PrecisePanel _panel = new PrecisePanel();
        private readonly CornerAxes _arrows = new CornerAxes();
        private readonly Adjustment _heldPiece = new Adjustment();
        private readonly StillGhost _stillGhost;
        private readonly PlacedPieceMover _placedPiece;

        /// <summary>What the wheel changes now. Null when off.</summary>
        private Adjustment _target;
        private PreciseTool _tool;

        /// <summary>Which side of the target is away from the player. Chosen once, so it does not change when the player looks around.</summary>
        private int _quarters;
        private float _wheelUsedTime = float.NegativeInfinity;
        private int _escapedFrame = -1;

        public PreciseMode(BuildingToolsPlugin plugin, BuildRunner runner)
        {
            _plugin = plugin;
            _stillGhost = new StillGhost(_heldPiece);
            _placedPiece = new PlacedPieceMover(runner);
        }

        /// <summary>The build key raises and lowers the piece in this mode, so the building tools must wait.</summary>
        public bool IsOn => _target != null;

        /// <summary>True while on, and in the frame when Escape ended it, so Escape does nothing else.</summary>
        public bool IsUsingEscape => IsOn || _escapedFrame == Time.frameCount;

        public bool IsUsingWheel => IsForHeldPiece || IsForPlacedPiece;

        /// <summary>True while a built piece is picked up. The ghost piece is hidden then, and a click puts the built piece down.</summary>
        public bool IsForPlacedPiece => _target == _placedPiece.Adjustment;

        /// <summary>True while the wheel changes the ghost piece. The other tools go first.</summary>
        private bool IsForHeldPiece
        {
            get
            {
                Player player = Player.m_localPlayer;
                return _target == _heldPiece && CanBeUsed(player) && !_plugin.Filling.ShouldReplaceNormalPlacement(player) && !Hud.IsPieceSelectionVisible();
            }
        }

        private float TurnOfTarget => _target.BaseTurn + _target.Turn;

        private Quaternion Directions => Quaternion.Euler(0f, MoveDirections.DegreesOf(TurnOfTarget, _quarters), 0f);

        private bool IsMoving => _tool == PreciseTool.Move;

        public void Dispose()
        {
            _placedPiece.LetGo();
            _arrows.Dispose();
        }

        public bool IsAdjusting(Adjustment adjustment) => _target == adjustment;

        /// <summary>A tool calls this when what it was drawing or placing is done or gone.</summary>
        public void Stop(Adjustment adjustment)
        {
            adjustment.Reset();
            _target = _target == adjustment ? null : _target;
        }

        public void HandleKeys()
        {
            Player player = Player.m_localPlayer;
            if (IsOn && !CanGoOn(player))
            {
                Close(player);
            }

            if (!CanBeUsed(player) || !FillController.CanTakeInput(player))
            {
                return;
            }

            if (IsOn && ZInput.GetKeyDown(KeyCode.Escape, false))
            {
                _escapedFrame = Time.frameCount;
                Close(player);
            }
            else if (ZInput.GetKeyDown(_plugin.RotationKey.Value, false))
            {
                OpenOrSwitch(player);
            }
        }

        public void Update()
        {
            Player player = Player.m_localPlayer;
            ReadWheel(player);
            if (IsForPlacedPiece)
            {
                _placedPiece.Show();
            }

            ShowArrows(player);
        }

        /// <summary>Call when the game itself has turned the held piece.</summary>
        public void ForgetWheel() => _gameWheel.Release();

        public Quaternion Adjust(Quaternion normalRotation) => IsForHeldPiece ? _heldPiece.Rotation : normalRotation;

        /// <summary>After the game has snapped the ghost piece to its place.</summary>
        public void PlaceGhost(Player player, GameObject ghostPiece)
        {
            if (player == Player.m_localPlayer && ghostPiece != null && IsForHeldPiece)
            {
                _stillGhost.Place(player, ghostPiece);
            }
        }

        /// <summary>The next piece follows the aim again, so two are never built in the same place.</summary>
        public void OnPiecePlaced() => _stillGhost.Release();

        /// <summary>The game copies the kind of a built piece, and only a rough angle.</summary>
        public void CopyFrom(Piece piece)
        {
            if (_target == _heldPiece && piece != null)
            {
                _stillGhost.Release();
                _heldPiece.SetAngles(piece.transform.eulerAngles);
            }
        }

        /// <summary>Returns true when the click was for the built piece that is picked up.</summary>
        public bool TryClick(Player player)
        {
            if (player != Player.m_localPlayer || !IsForPlacedPiece)
            {
                return false;
            }

            string problem = _placedPiece.PutDown(player);
            if (problem == null)
            {
                Close(player);
            }
            else
            {
                player.Message(MessageHud.MessageType.Center, problem);
            }

            return true;
        }

        public void Draw()
        {
            if (_target == null || (_target == _heldPiece && !IsForHeldPiece) || Hud.IsPieceSelectionVisible())
            {
                return;
            }

            List<PanelLine> lines = IsMoving ? LinesForMoving() : LinesForRotation();
            string otherTool = IsMoving ? "turn it instead" : "move it instead";
            lines.Add(new PanelLine(otherTool, string.Empty, new PanelKey(PrecisePanel.NameOf(_plugin.RotationKey.Value), ZInput.GetKey(_plugin.RotationKey.Value, false))));
            lines.Add(new PanelLine(EscapeText(), string.Empty, new PanelKey("Esc", ZInput.GetKey(KeyCode.Escape, false))));
            _panel.Draw(TabNames, (int)_tool, lines, Hint());
        }

        public void Use(int steps)
        {
            if (steps == 0)
            {
                return;
            }

            _wheelUsedTime = Time.unscaledTime;
            if (HeldKeys.IsControlHeld)
            {
                _plugin.Crouching.OnWheelUsed();
            }

            if (IsChoosingStep())
            {
                ChangeStepSize(steps > 0);
            }
            else if (IsMoving)
            {
                Move(steps);
            }
            else
            {
                _target.Use(steps, _plugin.RotationStep.Value);
            }
        }

        private bool CanBeUsed(Player player)
        {
            return player != null && _plugin.HasPreciseRotation.Value && player.InPlaceMode() && HoePieces.ToolInHand(player) == null;
        }

        private bool CanGoOn(Player player)
        {
            if (!CanBeUsed(player))
            {
                return false;
            }

            // With Repair chosen there is no ghost piece, and the menu of the hammer uses the same keys.
            return IsForPlacedPiece ? _placedPiece.CanGoOn(player) : _target != _heldPiece || !_plugin.Hammer.IsHoldingRepairHammer(player);
        }

        private void OpenOrSwitch(Player player)
        {
            if (IsOn)
            {
                _tool = IsMoving ? PreciseTool.Rotate : PreciseTool.Move;
                ChooseDirections();
                return;
            }

            Adjustment target = _plugin.Filling.Adjustable ?? _plugin.Hammer.Adjustable;
            if (target != null)
            {
                Open(target);
            }
            else if (!_plugin.Filling.IsUsingEscape)
            {
                OpenForPiece(player);
            }
        }

        private void OpenForPiece(Player player)
        {
            if (HeldKeys.IsBuildKeyHeld || _plugin.Hammer.IsHoldingRepairHammer(player))
            {
                PickUpPlacedPiece(player);
            }
            else
            {
                _heldPiece.Reset();
                _heldPiece.SetAngles(new Vector3(0f, ScrollWheel.TurnDegreesOf(player), 0f));
                Open(_heldPiece);
            }
        }

        private void PickUpPlacedPiece(Player player)
        {
            if (!HoePieces.IsHoldingHammer(player))
            {
                return;
            }

            string problem = _placedPiece.PickUp(player, player.GetHoveringPiece());
            if (problem == null)
            {
                Open(_placedPiece.Adjustment);
            }
            else
            {
                player.Message(MessageHud.MessageType.Center, problem);
            }
        }

        private void Open(Adjustment target)
        {
            _target = target;
            _tool = PreciseTool.Rotate;
            _wheel.Forget();
            ChooseDirections();
        }

        /// <summary>A room or a copy stays as it is now. A built piece goes back, and the ghost piece gets an angle of the game.</summary>
        private void Close(Player player)
        {
            if (_target == _heldPiece && player != null)
            {
                ScrollWheel.TurnTo(player, _heldPiece.Turn);
            }

            _stillGhost.Release();
            _placedPiece.LetGo();
            _target = null;
        }

        private void ChooseDirections() => _quarters = MoveDirections.QuartersToLook(TurnOfTarget, GameCamera.instance.transform.forward);

        private void ReadWheel(Player player)
        {
            if (!IsUsingWheel)
            {
                _gameWheel.Release();
                return;
            }

            // The game turns some pieces with the same wheel, and that must not be left over for later.
            _gameWheel.ReadSteps(player);
            if (FillController.CanTakeInput(player) && !Hud.IsPieceSelectionVisible())
            {
                Use(_wheel.ReadSteps());
            }
        }

        private void Move(int steps)
        {
            if (_target == _heldPiece && !_stillGhost.IsStill)
            {
                if (!_stillGhost.Hold(Player.m_localPlayer))
                {
                    return;
                }

                ChooseDirections();
            }

            Vector3 direction = Vector3.zero;
            direction[AxisOfHeldKeys()] = 1f;
            _target.Move(Directions * direction * (steps * _plugin.MoveStep.Value));
        }

        private static int AxisOfHeldKeys()
        {
            const int Across = 0;
            const int Up = 1;
            const int Away = 2;
            if (HeldKeys.IsControlHeld)
            {
                return Up;
            }

            return HeldKeys.IsShiftHeld ? Across : Away;
        }

        /// <summary>With the build key as well, rotation raises and lowers.</summary>
        private bool IsChoosingStep() => HeldKeys.IsControlHeld && HeldKeys.IsShiftHeld && (IsMoving || !HeldKeys.IsBuildKeyHeld);

        private void ChangeStepSize(bool isLarger)
        {
            if (IsMoving)
            {
                _plugin.MoveStep.Value = MoveDirections.NextStep(MoveSteps, _plugin.MoveStep.Value, isLarger);
            }
            else
            {
                _plugin.RotationStep.Value = MoveDirections.NextStep(RotationSteps, _plugin.RotationStep.Value, isLarger);
            }
        }

        private void ShowArrows(Player player)
        {
            GameObject shown = IsMoving ? ShownObject(player) : null;
            if (shown == null || !shown.activeInHierarchy)
            {
                _arrows.Hide();
                return;
            }

            if (_target == _heldPiece && !_stillGhost.IsStill)
            {
                // The piece still follows the aim, so there is nothing to be confused about yet.
                ChooseDirections();
            }

            Vector3Int chosen = Vector3Int.zero;
            chosen[AxisOfHeldKeys()] = IsChoosingStep() ? 0 : 1;
            _arrows.Show(MiddleOf(shown), Directions, Vector3Int.one, chosen);
        }

        private GameObject ShownObject(Player player)
        {
            if (IsForPlacedPiece)
            {
                return _placedPiece.Model;
            }

            return IsForHeldPiece ? StillGhost.GhostOf(player) : null;
        }

        private static Vector3 MiddleOf(GameObject shown)
        {
            List<Bounds> bounds = shown.GetComponentsInChildren<MeshRenderer>().Select(renderer => renderer.bounds).ToList();
            return bounds.Count == 0
                ? shown.transform.position
                : bounds.Aggregate((all, next) =>
                {
                    all.Encapsulate(next);
                    return all;
                }).center;
        }

        private List<PanelLine> LinesForRotation()
        {
            string height = $"{_target.Height:0.##} m";
            return new List<PanelLine>
            {
                WheelLine("Turn", Degrees(_target.Turn), false, false, false),
                WheelLine("Tilt", Degrees(_target.Tilt), false, true, false),
                WheelLine("Roll", Degrees(_target.Roll), false, false, true),
                WheelLine("Up, down", height, true, false, false),
                WheelLine("Faster", height, true, true, false),
                WheelLine("Step", $"{_plugin.RotationStep.Value:0.##}°", false, true, true)
            };
        }

        private List<PanelLine> LinesForMoving()
        {
            Vector3 moved = Quaternion.Inverse(Directions) * _target.Offset;
            PanelLine DirectionLine(string text, int axis, bool isShiftUsed, bool isControlUsed)
            {
                PanelLine line = WheelLine(text, Metres(moved[axis]), false, isShiftUsed, isControlUsed);
                line.Color = CornerAxes.ColorOf(axis);
                return line;
            }

            return new List<PanelLine>
            {
                DirectionLine("Away, back", 2, false, false),
                DirectionLine("Right, left", 0, true, false),
                DirectionLine("Up, down", 1, false, true),
                WheelLine("Step", $"{_plugin.MoveStep.Value:0.##} m", false, true, true)
            };
        }

        private PanelLine WheelLine(string text, string value, bool isBuildKeyUsed, bool isShiftUsed, bool isControlUsed)
        {
            List<PanelKey> keys = new List<PanelKey>();
            void AddKey(bool isUsed, string name, bool isPressed)
            {
                if (isUsed)
                {
                    keys.Add(new PanelKey(name, isPressed));
                }
            }

            // The build key does nothing while moving, so it does not matter there.
            bool isChosen = (IsMoving || HeldKeys.IsBuildKeyHeld == isBuildKeyUsed) && HeldKeys.IsShiftHeld == isShiftUsed && HeldKeys.IsControlHeld == isControlUsed;
            AddKey(isBuildKeyUsed, PrecisePanel.NameOf(_plugin.SimKey.Value), HeldKeys.IsBuildKeyHeld);
            AddKey(isControlUsed, "Ctrl", HeldKeys.IsControlHeld);
            AddKey(isShiftUsed, "Shift", HeldKeys.IsShiftHeld);
            AddKey(true, "Scroll", isChosen && Time.unscaledTime - _wheelUsedTime < SecondsWheelLightsUp);
            return new PanelLine(text, value, keys.ToArray()) { IsChosen = isChosen };
        }

        private string EscapeText()
        {
            if (IsForPlacedPiece)
            {
                return "Cancel, put it back";
            }

            return _target == _heldPiece ? "Back to normal" : "Done, keep it";
        }

        private string Hint()
        {
            if (IsForPlacedPiece)
            {
                return "Click to put the piece here";
            }

            if (_target != _heldPiece)
            {
                return string.Empty;
            }

            return _stillGhost.IsStill ? "The piece stays here. Click to build it" : FollowingHint();
        }

        private string FollowingHint() => IsMoving ? "Aim, then scroll to hold the piece still" : string.Empty;

        private static string Degrees(float degrees) => $"{(degrees > 180f ? degrees - 360f : degrees):0.##}°";

        /// <summary>Adding up small steps can give a tiny number below zero, which would be shown as -0.</summary>
        private static string Metres(float metres) => $"{(Mathf.Abs(metres) < 0.005f ? 0f : metres):0.##} m";
    }

    [HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
    internal static class UsePreciseRotationPatch
    {
        /// <summary>The first rotation that the game makes here is the one of the held piece.</summary>
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo euler = AccessTools.Method(typeof(Quaternion), nameof(Quaternion.Euler), new[] { typeof(float), typeof(float), typeof(float) });
            List<CodeInstruction> code = instructions.ToList();
            int index = code.FindIndex(instruction => instruction.Calls(euler));
            if (index < 0)
            {
                BuildingToolsPlugin.Log.LogWarning("The game turns pieces in another way now, so precise rotation does not work.");
                return code;
            }

            code.Insert(index + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(UsePreciseRotationPatch), nameof(Adjust))));
            return code;
        }

        /// <summary>Runs after the game has placed the held piece, so the tools can show it somewhere else.</summary>
        private static void Postfix(Player __instance) => BuildingToolsPlugin.Instance.Filling.PlaceHeldPiece(__instance);

        private static Quaternion Adjust(Quaternion rotation) => BuildingToolsPlugin.Instance.Precise.Adjust(rotation);
    }

    /// <summary>These turn the held piece without the scroll wheel, which must not count as scrolling.</summary>
    [HarmonyPatch]
    internal static class DoNotCountOtherTurnsPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { "CopyPiece", "PlacePiece", "SetupPlacementGhost" }.Select(name => AccessTools.Method(typeof(Player), name));
        }

        private static void Postfix(Player __instance)
        {
            if (__instance == Player.m_localPlayer)
            {
                BuildingToolsPlugin.Instance.Precise.ForgetWheel();
                BuildingToolsPlugin.Instance.Filling.ForgetWheel();
            }
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
    internal static class LetGoOfPlacedGhostPatch
    {
        private static void Postfix(Player __instance)
        {
            if (__instance == Player.m_localPlayer)
            {
                BuildingToolsPlugin.Instance.Precise.OnPiecePlaced();
            }
        }
    }

    [HarmonyPatch(typeof(Player), "CopyPiece")]
    internal static class CopyPreciseRotationPatch
    {
        private static void Postfix(Player __instance, bool __result)
        {
            if (__result && __instance == Player.m_localPlayer)
            {
                BuildingToolsPlugin.Instance.Precise.CopyFrom(__instance.GetHoveringPiece());
            }
        }
    }
}

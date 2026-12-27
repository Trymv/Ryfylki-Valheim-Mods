using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// A mode for turning the held piece a few degrees at a time, around all three axes. The scroll wheel turns it,
    /// and Shift and Ctrl choose the axis. The game still does the rest, such as snapping and placing.
    /// </summary>
    internal sealed class PreciseRotation
    {
        private static readonly float[] StepSizes = { 0.5f, 1f, 2f, 5f, 10f, 15f, 22.5f, 45f, 90f };

        private readonly BuildingToolsPlugin _plugin;
        private readonly ScrollWheel _scrollWheel = new ScrollWheel();
        private readonly GuiPainter _painter = new GuiPainter();
        private readonly Adjustment _heldPiece = new Adjustment();

        /// <summary>What the wheel turns now: the held piece, or something a tool is drawing or placing. Null when off.</summary>
        private Adjustment _target;

        public PreciseRotation(BuildingToolsPlugin plugin)
        {
            _plugin = plugin;
        }

        /// <summary>The build key raises and lowers the piece in this mode, so the building tools must wait.</summary>
        public bool IsOn => _target != null;

        /// <summary>True while the wheel turns the held piece in small steps. The other tools go first.</summary>
        public bool IsInUse
        {
            get
            {
                Player player = Player.m_localPlayer;
                return _target == _heldPiece && CanBeUsed(player) && !_plugin.Filling.ShouldReplaceNormalPlacement(player) && !Hud.IsPieceSelectionVisible();
            }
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
            if (!CanBeUsed(player))
            {
                _target = null;
                return;
            }

            if (_target == _heldPiece && _plugin.Hammer.IsHoldingRepairHammer(player))
            {
                // Nothing is held, and the menu of the hammer uses the same keys.
                _target = null;
            }

            if (ZInput.GetKeyDown(_plugin.RotationKey.Value, false) && FillController.CanTakeInput(player))
            {
                Toggle(player);
            }
        }

        public void ReadScrollWheel()
        {
            if (!IsInUse)
            {
                _scrollWheel.Release();
                return;
            }

            int steps = _scrollWheel.ReadSteps(Player.m_localPlayer);
            if (steps == 0)
            {
                return;
            }

            Use(steps);
        }

        /// <summary>Call when the game itself has turned the held piece.</summary>
        public void ForgetWheel() => _scrollWheel.Release();

        public Quaternion Adjust(Quaternion normalRotation) => IsInUse ? _heldPiece.Rotation : normalRotation;

        /// <summary>After the game has snapped the ghost piece to its place.</summary>
        public void Raise(Player player, GameObject ghostPiece)
        {
            if (player == Player.m_localPlayer && ghostPiece != null && ghostPiece.activeInHierarchy && IsInUse)
            {
                ghostPiece.transform.position += Vector3.up * _heldPiece.Height;
            }
        }

        /// <summary>The game copies the kind of a built piece, and only a rough angle.</summary>
        public void CopyFrom(Piece piece)
        {
            if (_target == _heldPiece && piece != null)
            {
                _heldPiece.SetAngles(piece.transform.eulerAngles);
            }
        }

        public void Draw()
        {
            bool isForPiece = _target == _heldPiece;
            if (_target == null || (isForPiece && !IsInUse) || Hud.IsPieceSelectionVisible())
            {
                return;
            }

            string[] lines =
            {
                $"Scroll: turn  {Readable(_target.Turn)}",
                $"Shift + scroll: tilt  {Readable(_target.Tilt)}",
                $"Ctrl + scroll: roll  {Readable(_target.Roll)}",
                $"{_plugin.SimKey.Value} + scroll: up and down  {_target.Height:0.##} m",
                $"{_plugin.SimKey.Value} + Shift + scroll: up and down, faster",
                $"Ctrl + Shift + scroll: step  {StepSize:0.##}°",
                $"{_plugin.RotationKey.Value}: {(isForPiece ? "back to normal" : "done, keep it like this")}"
            };
            float scale = GuiPainter.Scale;
            float lineHeight = 32f * scale;
            Rect panel = new Rect(40f * scale, Screen.height * 0.36f, 400f * scale, (lineHeight * (lines.Length + 1)) + (16f * scale));
            GuiPainter.Fill(panel, GuiPainter.PanelColor);
            Rect title = new Rect(panel.x, panel.y + (8f * scale), panel.width, lineHeight);
            GuiPainter.Fill(title, GuiPainter.ChosenColor);
            _painter.Text(title, "Precise rotation", Color.black, 20);
            for (int i = 0; i < lines.Length; i++)
            {
                _painter.Text(new Rect(panel.x, title.yMax + (i * lineHeight), panel.width, lineHeight), lines[i], Color.white, 18);
            }
        }

        private float StepSize => _plugin.RotationStep.Value;

        private bool CanBeUsed(Player player)
        {
            return player != null && _plugin.HasPreciseRotation.Value && player.InPlaceMode() && HoePieces.ToolInHand(player) == null;
        }

        private void Toggle(Player player)
        {
            if (_target != null)
            {
                TurnOff(player);
                return;
            }

            _target = _plugin.Filling.Adjustable ?? _plugin.Hammer.Adjustable;
            bool isOtherToolInUse = _plugin.Filling.IsActive || _plugin.Hammer.IsHoldingRepairHammer(player);
            if (_target == null && !isOtherToolInUse)
            {
                _target = _heldPiece;
                _heldPiece.Reset();
                _heldPiece.SetAngles(new Vector3(0f, ScrollWheel.TurnDegreesOf(player), 0f));
            }
        }

        /// <summary>A room or a copy keeps its new angle. A single piece goes back to the angles of the game.</summary>
        private void TurnOff(Player player)
        {
            if (_target == _heldPiece)
            {
                ScrollWheel.TurnTo(player, _heldPiece.Turn);
            }

            _target = null;
        }

        public void Use(int steps)
        {
            if (steps == 0)
            {
                return;
            }

            if (HeldKeys.IsControlHeld)
            {
                _plugin.Crouching.OnWheelUsed();
            }

            if (HeldKeys.IsControlHeld && HeldKeys.IsShiftHeld && !HeldKeys.IsBuildKeyHeld)
            {
                ChangeStepSize(steps);
            }
            else
            {
                _target.Use(steps, StepSize);
            }
        }

        /// <summary>The setting can be any number, so this goes to the next one in the list.</summary>
        private void ChangeStepSize(int steps)
        {
            float current = StepSize;
            _plugin.RotationStep.Value = steps > 0
                ? StepSizes.Where(size => size > current).DefaultIfEmpty(StepSizes[StepSizes.Length - 1]).First()
                : StepSizes.Where(size => size < current).DefaultIfEmpty(StepSizes[0]).Last();
        }

        private static string Readable(float degrees) => $"{(degrees > 180f ? degrees - 360f : degrees):0.##}°";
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

        private static Quaternion Adjust(Quaternion rotation) => BuildingToolsPlugin.Instance.Rotating.Adjust(rotation);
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
                BuildingToolsPlugin.Instance.Rotating.ForgetWheel();
                BuildingToolsPlugin.Instance.Filling.ForgetWheel();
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
                BuildingToolsPlugin.Instance.Rotating.CopyFrom(__instance.GetHoveringPiece());
            }
        }
    }
}

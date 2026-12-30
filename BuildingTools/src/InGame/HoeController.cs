using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Gives the hoe and the cultivator another size, shape and angle, and runs the new choices in the menu of the hoe.</summary>
    internal sealed class HoeController : IDisposable
    {
        private const float SmallestRadius = 0.5f;
        private const float LargestRadius = 10f;
        private const float MetresPerStep = 0.5f;
        private const float DegreesPerStep = 15f;
        private const float TiltPerStep = 5f;
        private const float LargestTilt = 60f;
        private const float SecondsBetweenPlans = 0.1f;
        private const string StoneName = "Stone";
        private const float SecondsWithUndoHint = 5f;

        private static readonly AccessTools.FieldRef<Player, GameObject> HeldPieceField =
            AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

        private readonly BuildingToolsPlugin _plugin;
        private readonly TerrainHistory _history = new TerrainHistory();
        private readonly HoePreview _preview = new HoePreview();
        private readonly ScrollWheel _heldPieceTurn = new ScrollWheel();
        private readonly GuiPainter _painter = new GuiPainter();
        private float _sizeChange;
        private float _angle;
        private float _tilt;
        private float _nextPlanTime;
        private string _label = string.Empty;
        private HoeTool _tool;

        public HoeController(BuildingToolsPlugin plugin)
        {
            _plugin = plugin;
        }

        /// <summary>True while a tool of the hoe or the cultivator is in hand, so Ctrl and Shift can be used with the wheel.</summary>
        public bool IsActive => _tool != null;

        public bool IsUsingWheel => IsActive && (HeldKeys.IsShiftHeld || HeldKeys.IsControlHeld || HeldKeys.IsBuildKeyHeld);

        public void Dispose() => _preview.Dispose();

        public string UndoOrRedo(Player player, bool isRedo)
        {
            _nextPlanTime = 0f;
            string result = isRedo ? _history.Redo(player) : _history.Undo(player);
            WallFill.Forget();
            LogDetails(result);
            return result;
        }

        /// <summary>Seeds and saplings are planted by the game itself, so they are only remembered here.</summary>
        public bool IsPlanting(Player player, Piece piece)
        {
            return player == Player.m_localPlayer && _plugin.HasUndo.Value && HoePieces.IsHoldingHoeOrCultivator(player) && piece.GetComponent<TerrainOp>() == null;
        }

        public void RememberPlant(Player player, PlantedPiece plant, bool isCheated)
        {
            plant.IsFree = MaterialBalance.IsFree(player, plant.Prefab);
            _history.AddPlant(plant, isCheated);
        }

        public void UpdatePreview()
        {
            Player player = Player.m_localPlayer;
            bool canUse = player != null && _plugin.HasHoeTools.Value && !Hud.IsPieceSelectionVisible();
            _tool = canUse ? HoePieces.ToolInHand(player) : null;
            GameObject heldPiece = _tool == null ? null : HeldPieceField(player);
            if (_tool != null && FillController.CanTakeInput(player))
            {
                ReadScrollWheel(player);
            }

            if (heldPiece == null || !heldPiece.activeInHierarchy)
            {
                _preview.Hide();
                _label = string.Empty;
                return;
            }

            _preview.HideNormalPreview(heldPiece);
            if (_tool.Kind == HoeToolKind.FillToWalls)
            {
                Vector3 position = heldPiece.transform.position;
                WallFill.WorkOnPreview(ShapeAt(_tool, position), position.y);
            }

            if (Time.unscaledTime >= _nextPlanTime)
            {
                Show(player, heldPiece.transform.position);
                _nextPlanTime = Time.unscaledTime + SecondsBetweenPlans;
            }
        }

        public void Draw()
        {
            DrawUndoHint();
            if (!IsActive)
            {
                return;
            }

            if (HeldKeys.IsBuildKeyHeld)
            {
                DrawPanel();
            }

            string state = IsUsingWheel ? DescribeShape() + "\n" : string.Empty;
            _painter.ShadowedText(new Rect(Screen.width * 0.15f, Screen.height * 0.56f, Screen.width * 0.7f, Screen.height * 0.2f), state + _label, 20);
        }

        /// <summary>Returns null when the hoe or the cultivator can be used here. The game itself only looks at the middle.</summary>
        /// <param name="isClicking">False for the preview, which does not flash wards or wait for a plan.</param>
        public string FindProblem(Player player, bool isClicking)
        {
            HoeTool tool = HoePieces.ToolInHand(player);
            if (tool == null)
            {
                return null;
            }

            if (!_plugin.HasHoeTools.Value)
            {
                return tool.Kind == HoeToolKind.Normal ? null : "The hoe tools are turned off in the settings.";
            }

            Vector3 position = HeldPieceField(player).transform.position;
            BrushShape shape = ShapeAt(tool, position);
            bool isForbidden = shape.Outline().Exists(point =>
                Location.IsInsideNoBuildLocation(new Vector3(point.x, position.y, point.y)));
            if (isForbidden)
            {
                return "$msg_nobuildzone";
            }

            if (!PrivateArea.CheckAccess(position, shape.Reach, isClicking))
            {
                return "$msg_privatezone";
            }

            if (tool.Kind != HoeToolKind.FillToWalls)
            {
                return FindCostProblem(player, tool, shape, position.y, null);
            }

            IReadOnlyDictionary<(int X, int Y), float> fill = isClicking ? WallFill.Plan(shape, position.y) : WallFill.FindPreview(shape, position.y);
            return fill == null ? null : FindCostProblem(player, tool, shape, position.y, fill);
        }

        /// <summary>Prepares one use of the hoe. Finish it when the game has done its part. Null for anything that does not change the ground.</summary>
        public HoeStroke Begin(Player player, ref Piece piece, Vector3 position, bool isCheated)
        {
            HoeTool tool = _plugin.HasHoeTools.Value && player == Player.m_localPlayer ? HoePieces.ToolInHand(player) : null;
            if (tool == null || tool.Piece != piece)
            {
                return null;
            }

            BrushShape shape = ShapeAt(tool, position);
            bool isFree = MaterialBalance.IsFree(player, piece);
            MaterialBalance ownCost = isFree ? new MaterialBalance() : OwnCostOf(tool, shape, position.y, tool.Kind == HoeToolKind.FillToWalls ? WallFill.Plan(shape, position.y) : null);
            MaterialBalance totalCost = new MaterialBalance();
            totalCost.Add(ownCost);
            if (!isFree)
            {
                totalCost.AddPieces(piece, 1);
            }

            // The game looks up the terrain change by name, so it must be one that it knows.
            piece = tool.BasePiece;
            _nextPlanTime = 0f;
            string pieceName = tool.Piece.m_name;
            HoeStroke stroke = new HoeStroke(tool, shape, position, SettingsFor(tool), edit =>
            {
                edit.Cost = totalCost;
                edit.IsCheated = isCheated;
                edit.PieceName = pieceName;
                WallFill.Forget();
                _history.AddNew(edit);
                LogDetails($"{edit.Describe()} changed {edit.Zones.Sum(zone => zone.After.Count)} points of the ground");
            });

            // Last, so that nothing is paid if something goes wrong before.
            ownCost.Settle(player, isCheated);
            return stroke;
        }

        private static float NormalRadiusOf(HoeTool tool)
        {
            TerrainOp.Settings settings = tool.Operation.m_settings;
            return Mathf.Max(SmallestRadius, tool.Kind == HoeToolKind.PaintOnly ? settings.m_paintRadius : settings.GetRadius());
        }

        private float RadiusOf(HoeTool tool) => Mathf.Clamp(NormalRadiusOf(tool) + _sizeChange, SmallestRadius, LargestRadius);

        private BrushShape ShapeAt(HoeTool tool, Vector3 position)
        {
            return new BrushShape(new Vector2(position.x, position.z), RadiusOf(tool), _plugin.IsHoeSquare.Value, _angle, tool.Kind == HoeToolKind.PaintOnly ? 0f : _tilt);
        }

        private TerrainOp.Settings SettingsFor(HoeTool tool)
        {
            TerrainOp.Settings settings = HoeStroke.CopyOf(tool.Operation.m_settings);
            float factor = RadiusOf(tool) / NormalRadiusOf(tool);
            settings.m_levelRadius *= factor;

            // The game raises a bit less than it paints. A square should raise all that is inside the outline.
            settings.m_raiseRadius = _plugin.IsHoeSquare.Value ? RadiusOf(tool) : settings.m_raiseRadius * factor;
            settings.m_smoothRadius *= factor;
            settings.m_paintRadius = tool.IsFlattening ? RadiusOf(tool) : settings.m_paintRadius * factor;

            // Otherwise the game levels a square, also when a circle is chosen.
            settings.m_square = false;
            bool changesHeight = tool.Kind == HoeToolKind.Normal || tool.Kind == HoeToolKind.KeepRoad;
            settings.m_level &= changesHeight;
            settings.m_raise &= changesHeight;
            settings.m_smooth &= changesHeight;

            // The game would also paint the ground on the other side of the wall.
            settings.m_paintCleared &= tool.Kind != HoeToolKind.FillToWalls;
            return settings;
        }

        private string FindCostProblem(Player player, HoeTool tool, BrushShape shape, float height, IReadOnlyDictionary<(int X, int Y), float> fill)
        {
            if (tool.IsFlattening && TerrainEditor.MeasureFlattening(shape, height, tool.Kind, fill).Volume <= 0f)
            {
                return FlatGroundProblem(tool.Kind);
            }

            if (MaterialBalance.IsFree(player, tool.Piece))
            {
                return null;
            }

            MaterialBalance total = OwnCostOf(tool, shape, height, fill);
            total.AddPieces(tool.Piece, 1);
            return total.CanAfford(player) ? null : $"Not enough materials: {total.Describe(player)}";
        }

        private static string FlatGroundProblem(HoeToolKind kind)
        {
            switch (kind)
            {
                case HoeToolKind.FillToWalls:
                    return "There is no lower ground to fill here, or it would come through a wall or floor.";
                case HoeToolKind.FlattenWithStone:
                    return "There is no lower ground to fill here.";
                default:
                    return "There is no higher ground to remove here.";
            }
        }

        /// <summary>What this mod takes, on top of what the game takes for the piece.</summary>
        private MaterialBalance OwnCostOf(HoeTool tool, BrushShape shape, float height, IReadOnlyDictionary<(int X, int Y), float> fill)
        {
            MaterialBalance cost = new MaterialBalance();
            if (tool.UsesStone)
            {
                float volume = TerrainEditor.MeasureFlattening(shape, height, tool.Kind, fill).Volume;
                ItemDrop stone = ObjectDB.instance.GetItemPrefab(StoneName).GetComponent<ItemDrop>();
                cost.AddItem(stone, Mathf.CeilToInt(volume * _plugin.StonePerCubicMetre.Value));
            }

            float normalRadius = NormalRadiusOf(tool);
            float share = shape.Area / (Mathf.PI * normalRadius * normalRadius);
            foreach (Piece.Requirement requirement in tool.Piece.m_resources.Where(item => item.m_resItem != null && item.m_amount > 0))
            {
                cost.AddItem(requirement.m_resItem, Mathf.Max(0, Mathf.CeilToInt(requirement.m_amount * share) - requirement.m_amount));
            }

            return cost;
        }

        private void ReadScrollWheel(Player player)
        {
            // Some choices can be turned with the wheel in the normal game.
            if (!IsUsingWheel)
            {
                _heldPieceTurn.Release();
                return;
            }

            _heldPieceTurn.ReadSteps(player);
            float wheel = ZInput.GetMouseScrollWheel();
            if (wheel == 0f)
            {
                return;
            }

            int steps = Math.Sign(wheel);
            _nextPlanTime = 0f;
            if (HeldKeys.IsControlHeld)
            {
                _plugin.Crouching.OnWheelUsed();
            }

            if (HeldKeys.IsBuildKeyHeld)
            {
                _plugin.IsHoeSquare.Value = steps < 0;
            }
            else if (HeldKeys.IsControlHeld && HeldKeys.IsShiftHeld)
            {
                _tilt = Mathf.Clamp(_tilt + (steps * TiltPerStep), -LargestTilt, LargestTilt);
            }
            else if (HeldKeys.IsControlHeld)
            {
                _angle = Mathf.Repeat(_angle + (steps * DegreesPerStep), 360f);
            }
            else
            {
                float radius = Mathf.Clamp(RadiusOf(_tool) + (steps * MetresPerStep), SmallestRadius, LargestRadius);
                _sizeChange = radius - NormalRadiusOf(_tool);
            }
        }

        private void Show(Player player, Vector3 position)
        {
            BrushShape shape = ShapeAt(_tool, position);
            string problem = FindProblem(player, false);
            _preview.Show(shape, position.y, problem == null, _tool.IsFlattening || shape.IsTilted);
            _label = problem == null ? Describe(player, shape, position.y) : Localization.instance.Localize(problem);
        }

        private string Describe(Player player, BrushShape shape, float height)
        {
            IReadOnlyDictionary<(int X, int Y), float> fill = _tool.Kind == HoeToolKind.FillToWalls ? WallFill.FindPreview(shape, height) : null;
            if (fill == null && _tool.Kind == HoeToolKind.FillToWalls)
            {
                return "Looking for walls...";
            }

            string limit = string.Empty;
            string volumeText = string.Empty;
            if (_tool.IsFlattening)
            {
                (float volume, bool isLimited) = TerrainEditor.MeasureFlattening(shape, height, _tool.Kind, fill);
                volumeText = _tool.UsesStone ? $"Adds {volume:0.#} m³, " : $"Removes {volume:0.#} m³";
                limit = isLimited ? $"\nSome of it stops {TerrainLimit.Largest:0} m from the original ground" : string.Empty;
            }

            MaterialBalance cost = OwnCostOf(_tool, shape, height, fill);
            cost.AddPieces(_tool.Piece, 1);
            bool hasCost = _tool.UsesStone || (IsUsingWheel && _tool.Piece.m_resources.Length > 0);
            string costText = MaterialBalance.IsFree(player, _tool.Piece) ? "free" : cost.Describe(player);
            return volumeText + (hasCost ? costText : string.Empty) + limit;
        }

        private string DescribeShape()
        {
            float width = RadiusOf(_tool) * 2f;
            string size = _plugin.IsHoeSquare.Value ? $"Square {width:0.#} x {width:0.#} m" : $"Circle {width:0.#} m across";

            // Without a slope a square looks the same after a quarter turn, and a circle always does.
            if (_tilt != 0f)
            {
                return $"{size}, turned {_angle:0}°, slope {_tilt:0}°";
            }

            return _plugin.IsHoeSquare.Value ? $"{size}, turned {_angle % 90f:0}°" : size;
        }

        private void DrawUndoHint()
        {
            Player player = Player.m_localPlayer;
            bool isRecent = Time.unscaledTime - _history.LastChangeTime < SecondsWithUndoHint;
            if (isRecent && _plugin.HasUndo.Value && player != null && HoePieces.IsHoldingHoeOrCultivator(player) && !Hud.IsPieceSelectionVisible())
            {
                Rect place = new Rect(Screen.width * 0.15f, Screen.height * 0.7f, Screen.width * 0.7f, 40f * GuiPainter.Scale);
                _painter.ShadowedText(place, $"{_plugin.SimKey.Value} + {_plugin.UndoKey.Value}: undo", 18);
            }
        }

        private void LogDetails(string text)
        {
            if (_plugin.IsLoggingDetails.Value)
            {
                BuildingToolsPlugin.Log.LogInfo($"Hoe or cultivator: {text}");
            }
        }

        private void DrawPanel()
        {
            float scale = GuiPainter.Scale;
            float lineHeight = 34f * scale;
            string[] choices = { "Circle", "Square" };
            string[] hints = { "Scroll: circle or square", "Shift + scroll: size", "Ctrl + scroll: angle", "Ctrl + Shift + scroll: slope", $"{_plugin.SimKey.Value} + {_plugin.UndoKey.Value}: undo" };
            Rect panel = new Rect(40f * scale, Screen.height * 0.36f, 300f * scale, (lineHeight * (choices.Length + hints.Length)) + (16f * scale));
            GuiPainter.Fill(panel, GuiPainter.PanelColor);
            int chosen = _plugin.IsHoeSquare.Value ? 1 : 0;
            for (int i = 0; i < choices.Length + hints.Length; i++)
            {
                Rect line = new Rect(panel.x, panel.y + (8f * scale) + (i * lineHeight), panel.width, lineHeight);
                bool isHint = i >= choices.Length;
                if (i == chosen)
                {
                    GuiPainter.Fill(line, GuiPainter.ChosenColor);
                }

                Color normalColor = isHint ? GuiPainter.HintColor : Color.white;
                _painter.Text(line, isHint ? hints[i - choices.Length] : choices[i], i == chosen ? Color.black : normalColor, isHint ? 18 : 20);
            }
        }
    }

    /// <summary>One use of the hoe or the cultivator: lets the game do what it can, does the rest, and remembers what changed.</summary>
    internal sealed class HoeStroke
    {
        private static readonly Func<object, object> ShallowCopy =
            AccessTools.MethodDelegate<Func<object, object>>(AccessTools.Method(typeof(object), "MemberwiseClone"));

        private readonly HoeTool _tool;
        private readonly BrushShape _shape;
        private readonly Vector3 _position;
        private readonly TerrainOp.Settings _settings;
        private readonly TerrainOp.Settings _normalSettings;
        private readonly Action<TerrainEdit> _onFinished;
        private readonly List<TerrainZone> _zones;
        private readonly List<TerrainSnapshot> _before;

        public HoeStroke(HoeTool tool, BrushShape shape, Vector3 position, TerrainOp.Settings settings, Action<TerrainEdit> onFinished)
        {
            _tool = tool;
            _shape = shape;
            _position = position;
            _settings = settings;
            _onFinished = onFinished;
            _zones = TerrainZone.FindForChanging(position, shape.Reach + TerrainEditor.FillMargin);
            _before = _zones.ConvertAll(zone => zone.TakeSnapshot());
            _normalSettings = tool.Operation.m_settings;
            UseSettings(IsDoneByMod ? WithoutChanges(settings) : settings);
        }

        /// <summary>The game can only make level circles, and always paints over roads.</summary>
        private bool IsDoneByMod => _shape.IsSquare || _shape.IsTilted || IsKeepingRoad;

        private bool IsKeepingRoad => _tool.Kind == HoeToolKind.KeepRoad;

        public static TerrainOp.Settings CopyOf(TerrainOp.Settings settings) => (TerrainOp.Settings)ShallowCopy(settings);

        public void Finish()
        {
            UseSettings(_normalSettings);
            if (IsDoneByMod)
            {
                TerrainEditor.Apply(_zones, _shape, _position, _settings, IsKeepingRoad);
            }

            if (_tool.IsFlattening)
            {
                TerrainEditor.Flatten(_zones, _shape, _position.y, _tool.Kind);
            }

            if (IsDoneByMod || _tool.IsFlattening)
            {
                _zones.ForEach(zone => zone.Save());
                ClutterSystem.instance?.ResetGrass(_position, _shape.Reach);
            }

            _onFinished(new TerrainEdit { Centre = _position, Reach = _shape.Reach, Zones = FindChanges() });
        }

        private static TerrainOp.Settings WithoutChanges(TerrainOp.Settings settings)
        {
            TerrainOp.Settings copy = CopyOf(settings);
            copy.m_level = false;
            copy.m_raise = false;
            copy.m_smooth = false;
            copy.m_paintCleared = false;
            return copy;
        }

        /// <summary>The game reads the settings from its list of terrain changes, and the size from the piece.</summary>
        private void UseSettings(TerrainOp.Settings settings)
        {
            _tool.Operation.m_settings = settings;
            if (ObjectDB.instance.TryGetTerrainOp(_tool.BasePiece.name, out TerrainOp listed))
            {
                listed.m_settings = settings;
            }
        }

        private List<ZoneEdit> FindChanges()
        {
            List<ZoneEdit> edits = new List<ZoneEdit>();
            for (int i = 0; i < _zones.Count; i++)
            {
                TerrainSnapshot before = _before[i];
                TerrainSnapshot after = _zones[i].TakeSnapshot();
                List<int> changed = before.FindDifferences(after);
                if (changed.Count > 0)
                {
                    edits.Add(new ZoneEdit
                    {
                        ZonePosition = _zones[i].Position,
                        Before = changed.ConvertAll(index => new TerrainPoint(before, index)),
                        After = changed.ConvertAll(index => new TerrainPoint(after, index))
                    });
                }
            }

            return edits;
        }
    }
}

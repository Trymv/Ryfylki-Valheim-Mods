using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using RyfylkiSettlers.Trade;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>Shows where the things of a settler are, through walls, until Escape is pressed. Also shows the border of cities.</summary>
    internal static class Reveals
    {
        private const float EdgeOfScreen = 60f;

        private static readonly Color s_cityColor = new Color(1f, 0.75f, 0.25f);
        private static readonly HashSet<long> s_shownCities = new HashSet<long>();
        private static readonly Dictionary<long, AreaOutline> s_borders = new Dictionary<long, AreaOutline>();
        private static readonly List<HighlightBox> s_boxes = new List<HighlightBox>();

        private static readonly Color s_gateColor = new Color(1f, 0.35f, 0.2f);
        private static readonly Color s_aimedGateColor = Color.white;
        private static readonly List<PlaceMarker> s_gates = new List<PlaceMarker>();

        private static Kind s_kind;
        private static CommanderTable s_table;
        private static long s_settlerId;
        private static AreaOutline s_workArea;

        /// <summary>The number of the gate that the player looks at.</summary>
        private static int s_aimedGate = LookedAt.Nothing;

        private enum Kind
        {
            Nothing,
            Home,
            WorkArea,
            Settler,
            Merchant,
            Gates,
        }

        public static bool IsActive => s_kind != Kind.Nothing;

        public static void ShowHome(CommanderTable table, long settlerId) => Start(Kind.Home, table, settlerId);

        public static void ShowWorkArea(CommanderTable table, long settlerId) => Start(Kind.WorkArea, table, settlerId);

        public static void ShowSettler(CommanderTable table, long settlerId) => Start(Kind.Settler, table, settlerId);

        public static void ShowMerchant(CommanderTable table) => Start(Kind.Merchant, table, 0L);

        public static void ShowGates(CommanderTable table) => Start(Kind.Gates, table, 0L);

        public static bool IsBorderShown(CommanderTable table) => s_shownCities.Contains(ObjectId.Of(table));

        public static void SwitchBorder(CommanderTable table)
        {
            long tableId = ObjectId.GetOrMake(table);
            if (!s_shownCities.Remove(tableId))
            {
                s_shownCities.Add(tableId);
            }
        }

        public static void Stop()
        {
            s_kind = Kind.Nothing;
            s_table = null;
            s_aimedGate = LookedAt.Nothing;
            s_boxes.ForEach(box => box.Remove());
            s_boxes.Clear();
            s_workArea?.Remove();
            s_workArea = null;
        }

        public static void Update()
        {
            UpdateBorders();
            UpdateGates();
            if (!IsActive)
            {
                return;
            }

            SettlerRecord settler = s_table == null || !s_table.IsReady ? null : s_table.Record.Find(s_settlerId);
            if (settler == null && !IsShowingPlace)
            {
                Stop();
            }
            else if (!CityWindow.IsOpen && ZInput.GetKeyDown(KeyCode.Escape, false))
            {
                EscapeKey.Use();
                Stop();
            }
            else if (s_kind == Kind.Gates)
            {
                AimAtGates();
            }
            else
            {
                Show(settler);
            }
        }

        public static void DrawHint()
        {
            if (!IsActive || s_table == null || !s_table.IsReady)
            {
                return;
            }

            if (s_kind == Kind.Gates)
            {
                DrawGateHint();
                return;
            }

            string name = s_table.Record.Find(s_settlerId)?.Name;
            GuiTools.DrawText(new Rect(GuiTools.Width * 0.5f - 500f, 160f, 1000f, 30f), $"{Title(name)}    Esc: hide", 22, GuiTools.Orange);
            foreach (KeyValuePair<string, Component> thing in ThingsToShow(s_table, s_table.Record.Find(s_settlerId)))
            {
                DrawLabel(thing.Key, thing.Value);
            }
        }

        /// <summary>Things that belong to no settler, and are still there.</summary>
        private static bool IsShowingPlace
        {
            get
            {
                bool isTableHere = s_table != null && s_table.IsReady;
                return isTableHere && (s_kind == Kind.Gates ? s_table.Record.Gates.Count > 0 : s_kind == Kind.Merchant && MerchantStand.Of(s_table) != null);
            }
        }

        private static void AimAtGates()
        {
            Transform camera = GameCamera.instance.transform;
            List<Vector3> gates = s_table.Record.Gates;
            s_aimedGate = LookedAt.Find(camera.position, camera.forward, gates.Select(MiddleOf).ToList());
            bool isDeleting = s_aimedGate != LookedAt.Nothing && !CityWindow.IsOpen && GameAccess.CanTakeInput(Player.m_localPlayer) && ZInput.GetKeyDown(KeyCode.Delete, false);
            if (isDeleting)
            {
                CityActions.RemoveGate(s_table, gates[s_aimedGate]);
                s_aimedGate = LookedAt.Nothing;
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "The gate is removed");
            }
        }

        /// <summary>As high as somebody who stands there.</summary>
        private static Vector3 MiddleOf(Vector3 gate) => gate + Vector3.up;

        private static void DrawGateHint()
        {
            List<Vector3> gates = s_table.Record.Gates;
            float left = GuiTools.Width * 0.5f - 500f;
            GuiTools.DrawText(new Rect(left, 160f, 1000f, 30f), $"Gates of {s_table.Record.Title}    Esc: hide", 22, GuiTools.Orange);
            GuiTools.DrawText(new Rect(left, 190f, 1000f, 30f), s_aimedGate == LookedAt.Nothing ? "Look at a gate to remove it" : "Delete: remove this gate", 18, Color.white);
            for (int i = 0; i < gates.Count; i++)
            {
                DrawLabel($"Gate {i + 1}", gates[i], MiddleOf(gates[i]), i == s_aimedGate ? s_aimedGateColor : s_gateColor);
            }
        }

        private static void Start(Kind kind, CommanderTable table, long settlerId)
        {
            Stop();
            CityWindow.Close();
            s_kind = kind;
            s_table = table;
            s_settlerId = settlerId;
        }

        private static string Title(string name)
        {
            switch (s_kind)
            {
                case Kind.Home:
                    return $"Bed and chest of {name}";
                case Kind.WorkArea:
                    return $"Work area of {name}";
                case Kind.Merchant:
                    return "Looking for the merchant";
                default:
                    return $"Looking for {name}";
            }
        }

        private static void Show(SettlerRecord settler)
        {
            if (s_kind == Kind.WorkArea)
            {
                s_workArea = s_workArea ?? new AreaOutline(true);
                s_workArea.Show(settler.WorkArea, Color.green);
                return;
            }

            List<KeyValuePair<string, Component>> things = ThingsToShow(s_table, settler);
            while (s_boxes.Count < things.Count)
            {
                s_boxes.Add(new HighlightBox());
            }

            for (int i = 0; i < s_boxes.Count; i++)
            {
                s_boxes[i].Show(i < things.Count ? things[i].Value : null, Color.green);
            }
        }

        private static List<KeyValuePair<string, Component>> ThingsToShow(CommanderTable table, SettlerRecord settler)
        {
            List<KeyValuePair<string, Component>> things = new List<KeyValuePair<string, Component>>();
            if (settler != null && s_kind == Kind.Home)
            {
                things.Add(new KeyValuePair<string, Component>("Bed", table.Objects.FindBed(settler.BedId)));
                things.Add(new KeyValuePair<string, Component>("Chest", table.Objects.FindChest(settler.ChestId)));
            }
            else if (settler != null && s_kind == Kind.Settler)
            {
                things.Add(new KeyValuePair<string, Component>(settler.Name, SettlerBody.Of(settler.Id)));
            }

            else if (s_kind == Kind.Merchant)
            {
                things.Add(new KeyValuePair<string, Component>(MerchantStand.Title, MerchantStand.Of(table)));
            }

            things.RemoveAll(thing => thing.Value == null);
            return things;
        }

        /// <summary>The name and the distance. It stays at the edge of the screen when the thing is outside the view.</summary>
        private static void DrawLabel(string name, Component thing)
        {
            Vector3 place = thing.transform.position;
            DrawLabel(name, place, place + Vector3.up * (thing is Character ? 2.2f : 1.4f), Color.green);
        }

        private static void DrawLabel(string name, Vector3 thing, Vector3 top, Color color)
        {
            bool isInFront = GuiTools.TryFindOnScreen(top, out Vector2 place);

            // A point behind the camera comes out mirrored.
            place = isInFront ? place : new Vector2(GuiTools.Width - place.x, GuiTools.DesignHeight - EdgeOfScreen);
            place.x = Mathf.Clamp(place.x, EdgeOfScreen, GuiTools.Width - EdgeOfScreen);
            place.y = Mathf.Clamp(place.y, EdgeOfScreen, GuiTools.DesignHeight - EdgeOfScreen);
            float distance = Vector3.Distance(thing, Player.m_localPlayer.transform.position);
            GuiTools.DrawText(new Rect(place.x - 150f, place.y - 14f, 300f, 28f), $"{name} {distance:0} m", 18, color);
        }

        private static bool IsShowingGatesOf(CommanderTable table) => s_kind == Kind.Gates && table == s_table;

        private static void UpdateGates()
        {
            List<(Vector3 Place, Color Color)> gates = Cities.All
                .Where(table => IsBorderShown(table) || IsShowingGatesOf(table))
                .SelectMany(table => table.Record.Gates.Select((gate, i) => (gate, IsShowingGatesOf(table) && i == s_aimedGate ? s_aimedGateColor : s_gateColor)))
                .ToList();

            // The markers are lost when another world is loaded.
            s_gates.RemoveAll(marker => marker.IsLost);
            while (s_gates.Count < gates.Count)
            {
                s_gates.Add(new PlaceMarker(CityActions.GateSize));
            }

            while (s_gates.Count > gates.Count)
            {
                s_gates[s_gates.Count - 1].Remove();
                s_gates.RemoveAt(s_gates.Count - 1);
            }

            for (int i = 0; i < gates.Count; i++)
            {
                s_gates[i].Show(gates[i].Place, 0f, gates[i].Color);
            }
        }

        private static void UpdateBorders()
        {
            foreach (CommanderTable table in Cities.All)
            {
                long tableId = ObjectId.Of(table);
                s_borders.TryGetValue(tableId, out AreaOutline border);
                bool isUsable = border != null && !border.IsLost;
                if (s_shownCities.Contains(tableId))
                {
                    border = isUsable ? border : new AreaOutline(false);
                    s_borders[tableId] = border;
                    border.Show(table.Record.Area, s_cityColor);
                }
                else if (border != null)
                {
                    border.Remove();
                    s_borders.Remove(tableId);
                }
            }
        }
    }
}

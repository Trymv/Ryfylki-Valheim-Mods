using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    internal enum HoeToolKind
    {
        /// <summary>A normal choice of the game.</summary>
        Normal,
        FlattenWithStone,
        FlattenByDigging,

        /// <summary>Fills low ground like FlattenWithStone, but not through walls and floors.</summary>
        FillToWalls,
        PaintOnly
    }

    /// <summary>One choice in the menu of the hoe or the cultivator that changes the ground.</summary>
    internal sealed class HoeTool
    {
        public HoeTool(Piece piece, HoeToolKind kind, Piece basePiece)
        {
            Piece = piece;
            Kind = kind;
            BasePiece = basePiece;
        }

        public Piece Piece { get; }

        public HoeToolKind Kind { get; }

        /// <summary>The choice of the game that this one was made from. The game only knows how to use that one.</summary>
        public Piece BasePiece { get; }

        public TerrainOp Operation => BasePiece.GetComponent<TerrainOp>();

        public bool IsFlattening => UsesStone || Kind == HoeToolKind.FlattenByDigging;

        /// <summary>It adds ground, and that takes stone.</summary>
        public bool UsesStone => Kind == HoeToolKind.FlattenWithStone || Kind == HoeToolKind.FillToWalls;
    }

    /// <summary>Adds the new choices to the menu of the hoe, and knows which choice of the hoe or the cultivator is in hand.</summary>
    internal static class HoePieces
    {
        private const string HoeName = "Hoe";
        private const string CultivatorName = "Cultivator";
        private const string LevelName = "mud_road";
        private const string PathName = "path";
        private const string PavedName = "paved_road";

        private static readonly Dictionary<string, HoeTool> OwnTools = new Dictionary<string, HoeTool>();

        private static readonly AccessTools.FieldRef<Player, PieceTable> PiecesInHand =
            AccessTools.FieldRefAccess<Player, PieceTable>("m_buildPieces");

        private static PieceTable _table;
        private static PieceTable _cultivatorTable;
        private static GameObject _holder;

        public static bool IsHoldingHoe(Player player)
        {
            return IsHolding(player, _table);
        }

        public static bool IsHoldingHoeOrCultivator(Player player) => IsHoldingHoe(player) || IsHolding(player, _cultivatorTable);

        /// <summary>Null when something else than a change of the ground is chosen, such as a seed.</summary>
        public static HoeTool ToolInHand(Player player)
        {
            Piece piece = IsHoldingHoeOrCultivator(player) ? player.GetSelectedPiece() : null;
            if (piece == null || piece.GetComponent<TerrainOp>() == null)
            {
                return null;
            }

            return OwnTools.TryGetValue(piece.name, out HoeTool tool) ? tool : new HoeTool(piece, HoeToolKind.Normal, piece);
        }

        /// <summary>The list belongs to the game and lives until it closes, so this only has to happen once.</summary>
        public static void AddTo(ObjectDB database)
        {
            FindCultivator(database);
            PieceTable table = FindTable(database, HoeName);
            if (table == null || table == _table)
            {
                return;
            }

            _table = table;
            LogPieces(HoeName, table);
            Piece level = Find(LevelName);
            Add(level, HoeToolKind.FlattenWithStone, "Flatten with stone",
                "Fills up low ground with stone from your inventory, until it is as high as where you stand. Hold Shift to use the height you look at.");
            Add(level, HoeToolKind.FlattenByDigging, "Flatten by digging",
                "Removes high ground, until it is as low as where you stand. Hold Shift to use the height you look at.");
            Add(level, HoeToolKind.FillToWalls, "Fill",
                "Fills low ground up to the walls, but never through walls or floors, until it is as high as where you stand. Uses stone. Hold Shift to use the height you look at.");
            Add(Find(PathName), HoeToolKind.PaintOnly, null, "Makes a path without changing the height of the ground.");
            Add(Find(PavedName), HoeToolKind.PaintOnly, null, "Paves the ground without changing its height.");
            ShowOrHide();
        }

        public static void ShowOrHide()
        {
            foreach (HoeTool tool in OwnTools.Values.Where(tool => tool.Piece != null))
            {
                tool.Piece.m_enabled = BuildingToolsPlugin.Instance.HasHoeTools.Value;
            }
        }

        private static bool IsHolding(Player player, PieceTable table)
        {
            return table != null && player.InPlaceMode() && PiecesInHand(player) == table;
        }

        private static PieceTable FindTable(ObjectDB database, string itemName)
        {
            return database.GetItemPrefab(itemName)?.GetComponent<ItemDrop>().m_itemData.m_shared.m_buildPieces;
        }

        private static void FindCultivator(ObjectDB database)
        {
            PieceTable table = FindTable(database, CultivatorName);
            if (table != null && table != _cultivatorTable)
            {
                _cultivatorTable = table;
                LogPieces(CultivatorName, table);
            }
        }

        private static Piece Find(string nameStart)
        {
            return _table.m_pieces.Where(piece => piece != null && piece.GetComponent<TerrainOp>() != null)
                .FirstOrDefault(piece => piece.name.StartsWith(nameStart, StringComparison.OrdinalIgnoreCase))?.GetComponent<Piece>();
        }

        private static void Add(Piece basePiece, HoeToolKind kind, string title, string description)
        {
            if (basePiece == null)
            {
                BuildingToolsPlugin.Log.LogWarning($"The hoe has nothing to make '{description}' from, so it is left out.");
                return;
            }

            // Pieces under a turned off object do not start to work, so this is a prefab and not a piece in the world.
            if (_holder == null)
            {
                _holder = new GameObject("RyfylkiBuildingTools_HoePieces");
                _holder.SetActive(false);
                Object.DontDestroyOnLoad(_holder);
            }

            Piece piece = Object.Instantiate(basePiece.gameObject, _holder.transform).GetComponent<Piece>();
            piece.name = $"ryfylki_{kind}_{basePiece.name}";
            piece.m_name = title ?? basePiece.m_name + " (Path)";
            piece.m_description = description;
            piece.m_icon = HoeIcons.Create(basePiece.m_icon, kind);
            if (kind != HoeToolKind.PaintOnly)
            {
                piece.m_resources = Array.Empty<Piece.Requirement>();
            }

            OwnTools[piece.name] = new HoeTool(piece, kind, basePiece);
            _table.m_pieces.Add(piece.gameObject);
        }

        private static void LogPieces(string itemName, PieceTable table)
        {
            foreach (TerrainOp operation in table.m_pieces.Where(piece => piece != null).Select(piece => piece.GetComponent<TerrainOp>()).Where(operation => operation != null))
            {
                TerrainOp.Settings settings = operation.m_settings;
                BuildingToolsPlugin.Log.LogInfo(
                    $"{itemName}: {operation.name}, level {settings.m_level} {settings.m_levelRadius}, raise {settings.m_raise} {settings.m_raiseRadius} by {settings.m_raiseDelta} power {settings.m_raisePower}, "
                    + $"smooth {settings.m_smooth} {settings.m_smoothRadius}, paint {settings.m_paintCleared} {settings.m_paintType} {settings.m_paintRadius} strength {settings.m_paintStrength}, square {settings.m_square}");
            }
        }
    }
}

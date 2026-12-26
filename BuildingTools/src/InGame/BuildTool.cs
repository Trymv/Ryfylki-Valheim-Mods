using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal enum BuildTool
    {
        Fill,
        PolesUp,
        InsertDoor,
        Swap,
        DrawRoom,
        DrawCircle,
        Chimney,
        Foundation,
        Supports,
        Remove,
        CopyRoom
    }

    /// <summary>The tools that fit the held piece, and the one the player has chosen.</summary>
    internal sealed class ToolPicker
    {
        private readonly BuildingToolsPlugin _plugin;
        private readonly GuiPainter _painter = new GuiPainter();
        private PieceShape _shape = PieceShape.Other;
        private BuildTool _chosen = BuildTool.Fill;

        public ToolPicker(BuildingToolsPlugin plugin)
        {
            _plugin = plugin;
        }

        public BuildTool? Current
        {
            get
            {
                List<BuildTool> tools = AvailableTools().ToList();
                if (tools.Count == 0)
                {
                    return null;
                }

                return tools.Contains(_chosen) ? _chosen : tools[0];
            }
        }

        public bool IsDrawing => IsDrawingTool(Current);

        /// <summary>A copy can be placed with any piece in hand, and drawing goes on with any wall. All other tools start again with the first one.</summary>
        public void HoldPiece(PieceShape shape)
        {
            _shape = shape;
            bool isKept = _chosen == BuildTool.CopyRoom || (IsDrawingTool(_chosen) && FitsShape(_chosen));
            _chosen = isKept ? _chosen : BuildTool.Fill;
        }

        private static bool IsDrawingTool(BuildTool? tool) => tool == BuildTool.DrawRoom || tool == BuildTool.DrawCircle || tool == BuildTool.Chimney;

        public void ChooseFirst() => _chosen = BuildTool.Fill;

        /// <summary>Scrolling up gives positive steps and moves up in the list.</summary>
        public void Move(int steps)
        {
            List<BuildTool> tools = AvailableTools().ToList();
            if (tools.Count > 0)
            {
                _chosen = tools[(int)Mathf.Repeat(tools.IndexOf(Current.Value) - steps, tools.Count)];
            }
        }

        public void Draw()
        {
            List<BuildTool> tools = AvailableTools().ToList();
            _painter.DrawMenu(tools.ConvertAll(NameOf), Current.HasValue ? tools.IndexOf(Current.Value) : -1);
        }

        private IEnumerable<BuildTool> AvailableTools()
        {
            return _shape.CanFill
                ? System.Enum.GetValues(typeof(BuildTool)).Cast<BuildTool>().Where(tool => FitsShape(tool) && IsTurnedOn(tool))
                : Enumerable.Empty<BuildTool>();
        }

        private bool FitsShape(BuildTool tool)
        {
            if (_shape.Wall != null && _shape.Wall.IsDoor)
            {
                return tool == BuildTool.InsertDoor || tool == BuildTool.CopyRoom;
            }

            switch (tool)
            {
                case BuildTool.InsertDoor:
                    return false;
                case BuildTool.PolesUp:
                    return _shape.Pole != null;
                case BuildTool.Swap:
                case BuildTool.Remove:
                    return _shape.Pole == null;
                case BuildTool.DrawRoom:
                case BuildTool.DrawCircle:
                case BuildTool.Chimney:
                case BuildTool.Foundation:
                    return _shape.Wall != null;
                case BuildTool.Supports:
                    return _shape.Pole != null;
                default:
                    return true;
            }
        }

        private bool IsTurnedOn(BuildTool tool)
        {
            switch (tool)
            {
                case BuildTool.Swap:
                    return _plugin.HasSwap.Value;
                case BuildTool.PolesUp:
                    return _plugin.HasPoles.Value;
                case BuildTool.InsertDoor:
                    return _plugin.HasDoors.Value;
                case BuildTool.Remove:
                    return _plugin.HasRemover.Value;
                case BuildTool.DrawCircle:
                case BuildTool.DrawRoom:
                    return _plugin.HasDrawRoom.Value;
                case BuildTool.Chimney:
                    return _plugin.HasChimney.Value;
                case BuildTool.Foundation:
                    return _plugin.HasFoundation.Value;
                case BuildTool.Supports:
                    return _plugin.HasSupports.Value;
                case BuildTool.CopyRoom:
                    return _plugin.HasCopyRoom.Value;
                default:
                    return IsFillTurnedOn();
            }
        }

        private bool IsFillTurnedOn()
        {
            if (_shape.Floor != null)
            {
                return _plugin.HasFloors.Value;
            }

            if (_shape.Roof != null)
            {
                return _plugin.HasRoofs.Value;
            }

            return _shape.Pole != null ? _plugin.HasPoles.Value : _plugin.HasWallRows.Value;
        }

        private string NameOf(BuildTool tool)
        {
            switch (tool)
            {
                case BuildTool.Swap:
                    return "Swap material";
                case BuildTool.PolesUp:
                    return "Poles up";
                case BuildTool.InsertDoor:
                    return _shape.Wall.IsWindow ? "Put window in wall" : "Put door in wall";
                case BuildTool.Remove:
                    return "Remove";
                case BuildTool.DrawRoom:
                    return "Draw square";
                case BuildTool.DrawCircle:
                    return "Draw circle";
                case BuildTool.CopyRoom:
                    return "Copy a room";
                case BuildTool.Fill:
                    return NameOfFill();
                default:
                    return tool.ToString();
            }
        }

        private string NameOfFill()
        {
            if (_shape.Floor != null)
            {
                return "Fill floor";
            }

            if (_shape.Roof != null)
            {
                return "Build roof";
            }

            return _shape.Pole != null ? "Poles down" : "New wall row";
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    internal sealed class PlannedPiece
    {
        public PlannedPiece(Vector3 position, Quaternion rotation, IEnumerable<TilePart> cutParts, CutView view = CutView.Above)
            : this(position, rotation, cutParts == null ? null : FloorShapeSerializer.Serialize(cutParts.ToList(), view))
        {
        }

        public PlannedPiece(Vector3 position, Quaternion rotation, byte[] savedShape)
        {
            Position = position;
            Rotation = rotation;
            SavedShape = savedShape;
        }

        public Vector3 Position { get; }

        public Quaternion Rotation { get; }

        /// <summary>Null for an uncut piece.</summary>
        public byte[] SavedShape { get; }

        /// <summary>What to build. Null means the piece in the player's hand.</summary>
        public Piece Piece { get; set; }

        /// <summary>The surface in the world, for roofs. Used to predict what would fall.</summary>
        public IReadOnlyList<IReadOnlyList<Vector3>> Outlines { get; set; }

        /// <summary>False when it was built for free, so undoing it gives nothing back.</summary>
        public bool IsPaid { get; set; }
    }

    /// <summary>A built piece that makes room for a new one.</summary>
    internal sealed class ReplacedPiece
    {
        // The value the game writes on pieces that were built with cheats.
        private const int CheatedMark = 2;

        public ReplacedPiece(Piece standing)
        {
            ZDO savedData = standing.GetComponent<ZNetView>().GetZDO();
            Id = savedData.m_uid;
            IsCheated = savedData.GetInt(ZDOVars.s_cheated) == CheatedMark;
            IsPlacedByPlayer = standing.IsPlacedByPlayer();
            Placement = new PlannedPiece(standing.transform.position, standing.transform.rotation, CutPiece.SavedShapeOf(standing.gameObject))
            {
                Piece = PieceShapeCatalog.PrefabOf(standing.gameObject)
            };
        }

        public PlannedPiece Placement { get; }

        /// <summary>Changes when undo builds the piece again.</summary>
        public ZDOID Id { get; set; }

        public bool IsCheated { get; }

        public bool IsPlacedByPlayer { get; }
    }

    /// <summary>A flat surface of the preview, with a line along its edges.</summary>
    internal sealed class PreviewFace
    {
        public PreviewFace(IReadOnlyList<Vector3> corners, IReadOnlyList<float> lineWidths)
        {
            Corners = corners;
            LineWidths = lineWidths;
        }

        public IReadOnlyList<Vector3> Corners { get; }

        /// <summary>Width of the line from each corner to the next. Zero for no line.</summary>
        public IReadOnlyList<float> LineWidths { get; }
    }

    /// <summary>Everything that one click will do, or the reason why nothing can be done.</summary>
    internal sealed class BuildPlan
    {
        private BuildPlan(IReadOnlyList<PlannedPiece> pieces, IReadOnlyList<PreviewFace> faces)
        {
            Pieces = pieces;
            Faces = faces;
        }

        public IReadOnlyList<PlannedPiece> Pieces { get; }

        public IReadOnlyList<PreviewFace> Faces { get; }

        /// <summary>Set when the faces are relative to a place that moves, or null when they are positions in the world.</summary>
        public FloorFrame? FacesFrame { get; set; }

        /// <summary>Pieces that disappear when the new ones are built.</summary>
        public IReadOnlyList<Piece> ReplacedPieces { get; private set; } = new List<Piece>();

        /// <summary>True when the replaced pieces only make room for something new.</summary>
        public bool IsMakingOpenings { get; private set; }

        /// <summary>Null when the plan can be carried out.</summary>
        public string Problem { get; private set; }

        /// <summary>An extra line for the player, or null.</summary>
        public string Note { get; private set; }

        /// <summary>For a chimney: the roofs that can be on top, the best looking one first.</summary>
        public IReadOnlyList<Piece> PossibleCaps { get; set; } = new List<Piece>();

        /// <summary>For a click that builds nothing yet, such as choosing the first corner of a room.</summary>
        public Action OnClick { get; private set; }

        public static BuildPlan Ready(IReadOnlyList<PlannedPiece> pieces, IReadOnlyList<PreviewFace> faces, string note = null)
        {
            return new BuildPlan(pieces, faces) { Note = note };
        }

        public static BuildPlan Replacing(
            IReadOnlyList<Piece> oldPieces, IReadOnlyList<PlannedPiece> pieces, IReadOnlyList<PreviewFace> faces)
        {
            return new BuildPlan(pieces, faces) { ReplacedPieces = oldPieces };
        }

        /// <summary>Something new that needs holes in what stands there already.</summary>
        public static BuildPlan WithOpenings(
            IReadOnlyList<Piece> cutPieces, IReadOnlyList<PlannedPiece> pieces, IReadOnlyList<PreviewFace> faces)
        {
            return new BuildPlan(pieces, faces) { ReplacedPieces = cutPieces, IsMakingOpenings = true };
        }

        /// <summary>The same plan with one more line for the player.</summary>
        public BuildPlan WithNote(string note)
        {
            Note = Note == null ? note : Note + "\n" + note;
            return this;
        }

        /// <summary>The same plan turned around a point. It keeps what it says to the player.</summary>
        public BuildPlan Turned(Vector3 pivot, Quaternion turn)
        {
            Vector3 Moved(Vector3 position) => pivot + (turn * (position - pivot));
            List<PlannedPiece> pieces = Pieces.Select(piece => new PlannedPiece(Moved(piece.Position), turn * piece.Rotation, piece.SavedShape)
            {
                Piece = piece.Piece
            }).ToList();
            List<PreviewFace> faces = Faces.Select(face => new PreviewFace(face.Corners.Select(Moved).ToList(), face.LineWidths)).ToList();
            return new BuildPlan(pieces, faces) { Problem = Problem, Note = Note, OnClick = OnClick };
        }

        public static BuildPlan Refused(string problem, IReadOnlyList<PreviewFace> faces = null)
        {
            return new BuildPlan(new List<PlannedPiece>(), faces ?? new List<PreviewFace>()) { Problem = problem };
        }

        public static BuildPlan Step(string note, Action onClick, IReadOnlyList<PreviewFace> faces = null)
        {
            return new BuildPlan(new List<PlannedPiece>(), faces ?? new List<PreviewFace>()) { Note = note, OnClick = onClick };
        }

        public static string TooLargeMessage()
        {
            return $"This needs more than {BuildingToolsPlugin.Instance.MaximumPieceCount.Value} pieces.";
        }
    }
}

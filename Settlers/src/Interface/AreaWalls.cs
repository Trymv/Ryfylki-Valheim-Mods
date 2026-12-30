using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RyfylkiSettlers.Interface
{
    /// <summary>See-through walls around an area that is being changed. The side that moves is yellow, and two arrows show the chosen corner.</summary>
    internal sealed class AreaWalls
    {
        private const float Height = 3f;
        private const float BelowGround = -0.5f;
        private const float ArrowAboveGround = 0.4f;
        private const float ChosenArrowLength = 2f;
        private const float OtherArrowLength = 1.2f;
        private const float ArrowWidth = 0.25f;

        private static readonly Color s_right = new Color(0.2f, 1f, 0.5f, 0.3f);
        private static readonly Color s_wrong = new Color(1f, 0.2f, 0.15f, 0.3f);
        private static readonly Color s_chosen = new Color(1f, 0.9f, 0.2f, 0.45f);
        private static readonly Color s_widthArrow = new Color(1f, 0.15f, 0.1f);
        private static readonly Color s_lengthArrow = new Color(0.2f, 0.45f, 1f);

        /// <summary>The direction out of the area for each pair of corners, in the order of <see cref="AreaRectangle.Corners"/>.</summary>
        private static readonly Vector2Int[] s_sides = { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) };

        private readonly GameObject _root = new GameObject("Ryfylki area walls");
        private readonly AreaOutline _outline = new AreaOutline(false);
        private readonly Mesh _mesh = new Mesh { name = "Ryfylki area walls" };
        private readonly LineRenderer _widthArrow;
        private readonly LineRenderer _lengthArrow;
        private AreaRectangle _shownArea;
        private Vector2Int _shownSide;
        private bool _isShownRight;

        public AreaWalls()
        {
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = _root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SeeThrough.Normal;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _widthArrow = MakeArrow(s_widthArrow);
            _lengthArrow = MakeArrow(s_lengthArrow);
        }

        /// <param name="hasChosenSide">False while the whole area is being moved.</param>
        /// <param name="isRight">Red when the area cannot be used.</param>
        public void Show(AreaEditor editor, bool hasChosenSide, bool isRight)
        {
            Vector2Int side = hasChosenSide ? editor.Side : Vector2Int.zero;
            _outline.Show(editor.Area, isRight ? Color.white : s_wrong);
            ShowArrow(_widthArrow, editor, new Vector2Int(editor.Corner.x, 0), hasChosenSide);
            ShowArrow(_lengthArrow, editor, new Vector2Int(0, editor.Corner.y), hasChosenSide);
            if (!editor.Area.Equals(_shownArea) || side != _shownSide || isRight != _isShownRight)
            {
                _shownArea = editor.Area;
                _shownSide = side;
                _isShownRight = isRight;
                MakeWalls(isRight ? s_right : s_wrong);
            }
        }

        public void Remove()
        {
            _outline.Remove();
            Object.Destroy(_mesh);
            Object.Destroy(_root);
        }

        private static void ShowArrow(LineRenderer arrow, AreaEditor editor, Vector2Int side, bool isShown)
        {
            arrow.enabled = isShown;
            Vector3 start = Ground.PointOn(editor.CornerPosition, ArrowAboveGround);
            Vector3 direction = editor.Area.ToWorldDirection(new Vector3(side.x, 0f, side.y));
            float length = side == editor.Side ? ChosenArrowLength : OtherArrowLength;
            const float headStart = 0.65f;

            // Two points at the same place make the head start with its full width at once.
            arrow.positionCount = 4;
            arrow.SetPositions(new[] { start, start + direction * (length * headStart), start + direction * (length * (headStart + 0.01f)), start + direction * length });
            arrow.widthCurve = new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(headStart, 0.4f), new Keyframe(headStart + 0.01f, 1f), new Keyframe(1f, 0f));
        }

        private void MakeWalls(Color normalColor)
        {
            Vector3[] corners = _shownArea.Corners();
            List<Vector3> points = new List<Vector3>();
            List<Color> colors = new List<Color>();
            List<int> triangles = new List<int>();
            for (int i = 0; i < corners.Length; i++)
            {
                Color color = (s_sides[i] == _shownSide ? s_chosen : normalColor).linear;
                List<Vector3> feet = Ground.LineBetween(corners[i], corners[(i + 1) % corners.Length], BelowGround);
                feet.Add(Ground.PointOn(corners[(i + 1) % corners.Length], BelowGround));
                AddWall(feet, color, points, colors, triangles);
            }

            _mesh.Clear();
            _mesh.SetVertices(points);
            _mesh.SetColors(colors);
            _mesh.SetTriangles(triangles, 0);
            _mesh.RecalculateBounds();
        }

        private static void AddWall(List<Vector3> feet, Color color, List<Vector3> points, List<Color> colors, List<int> triangles)
        {
            int first = points.Count;
            points.AddRange(feet.SelectMany(foot => new[] { foot, foot + Vector3.up * (Height - BelowGround) }));
            colors.AddRange(Enumerable.Repeat(color, feet.Count * 2));
            for (int i = 0; i < feet.Count - 1; i++)
            {
                int corner = first + i * 2;
                triangles.AddRange(new[] { corner, corner + 1, corner + 2, corner + 2, corner + 1, corner + 3 });
            }
        }

        private LineRenderer MakeArrow(Color color)
        {
            GameObject part = new GameObject("Arrow");
            part.transform.SetParent(_root.transform);
            LineRenderer line = part.AddComponent<LineRenderer>();
            line.sharedMaterial = SeeThrough.ThroughWalls;
            line.widthMultiplier = ArrowWidth;
            line.startColor = color;
            line.endColor = color;
            return line;
        }
    }
}

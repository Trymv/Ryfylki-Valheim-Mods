using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>A coloured line on the ground around an area, with posts at the corners.</summary>
    internal sealed class AreaOutline
    {
        private const float LineWidth = 0.15f;
        private const float AboveGround = 0.25f;
        private const float PostHeight = 4f;

        /// <summary>The ground far away can be loaded later, or changed with a hoe.</summary>
        private const float SecondsBetweenUpdates = 5f;

        private readonly GameObject _root = new GameObject("Ryfylki area");
        private readonly Material _material;
        private readonly LineRenderer _border;
        private readonly List<LineRenderer> _posts;
        private AreaRectangle _shown;
        private float _nextUpdate;

        /// <param name="isSeenThroughWalls">Otherwise the line disappears behind hills and houses.</param>
        public AreaOutline(bool isSeenThroughWalls)
        {
            _material = isSeenThroughWalls ? SeeThrough.ThroughWalls : SeeThrough.Normal;
            _border = MakeLine();
            _border.loop = true;
            _posts = Enumerable.Range(0, 4).Select(_ => MakeLine()).ToList();
        }

        /// <summary>The game removes everything in the world when the player leaves it.</summary>
        public bool IsLost => _root == null;

        public void Show(AreaRectangle area, Color color)
        {
            Paint(_border, color);
            _posts.ForEach(post => Paint(post, color));
            if (area.Equals(_shown) && Time.time < _nextUpdate)
            {
                return;
            }

            _shown = area;
            _nextUpdate = Time.time + SecondsBetweenUpdates;
            List<Vector3> points = Ground.LineAround(area, AboveGround);
            _border.positionCount = points.Count;
            _border.SetPositions(points.ToArray());
            Vector3[] corners = area.Corners();
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 foot = Ground.PointOn(corners[i], AboveGround);
                _posts[i].positionCount = 2;
                _posts[i].SetPositions(new[] { foot, foot + Vector3.up * PostHeight });
            }
        }

        public void Remove() => Object.Destroy(_root);

        private static void Paint(LineRenderer line, Color color)
        {
            line.startColor = color;
            line.endColor = color;
        }

        private LineRenderer MakeLine()
        {
            GameObject part = new GameObject("Line");
            part.transform.SetParent(_root.transform);
            LineRenderer line = part.AddComponent<LineRenderer>();
            line.sharedMaterial = _material;
            line.widthMultiplier = LineWidth;
            line.positionCount = 0;
            return line;
        }
    }
}

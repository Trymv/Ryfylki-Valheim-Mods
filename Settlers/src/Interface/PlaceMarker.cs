using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>A square on the ground.</summary>
    internal sealed class PlaceMarker
    {
        private const float LineWidth = 0.06f;
        private const float AboveGround = 0.1f;

        private readonly LineRenderer _line;
        private readonly float _size;

        /// <param name="size">The side of the square, in metres.</param>
        public PlaceMarker(float size)
        {
            _size = size;
            _line = new GameObject("Ryfylki place").AddComponent<LineRenderer>();
            _line.sharedMaterial = SeeThrough.ThroughWalls;
            _line.widthMultiplier = LineWidth;
            _line.loop = true;
            _line.positionCount = 0;
        }

        public bool IsLost => _line == null;

        public void Show(Vector3 place, float yaw, Color color)
        {
            _line.startColor = color;
            _line.endColor = color;
            Vector3[] corners = new AreaRectangle(place + Vector3.up * AboveGround, _size, _size, yaw).Corners();
            _line.positionCount = corners.Length;
            _line.SetPositions(corners);
        }

        public void Remove() => Object.Destroy(_line.gameObject);
    }
}

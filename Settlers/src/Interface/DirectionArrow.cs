using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>An arrow just above the ground.</summary>
    internal sealed class DirectionArrow
    {
        private const float LineWidth = 0.1f;
        private const float AboveGround = 0.25f;

        /// <summary>Drawn in one line: along the shaft to the point, and over both sides of the head. Seen from above, forward is up.</summary>
        private static readonly Vector3[] s_shape =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(0f, 0f, 2f),
            new Vector3(-0.4f, 0f, 1.5f),
            new Vector3(0f, 0f, 2f),
            new Vector3(0.4f, 0f, 1.5f),
        };

        private readonly LineRenderer _line;

        public DirectionArrow()
        {
            _line = new GameObject("Ryfylki direction").AddComponent<LineRenderer>();
            _line.sharedMaterial = SeeThrough.ThroughWalls;
            _line.widthMultiplier = LineWidth;
            _line.positionCount = 0;
        }

        public void Show(Vector3 place, float yaw, Color color)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            _line.startColor = color;
            _line.endColor = color;
            _line.positionCount = s_shape.Length;
            _line.SetPositions(s_shape.Select(point => place + Vector3.up * AboveGround + turn * point).ToArray());
        }

        public void Remove() => Object.Destroy(_line.gameObject);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildingTools.Geometry;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Lines on the ground around what the hoe will change, and at the height it will get.</summary>
    internal sealed class HoePreview : IDisposable
    {
        private const float HeightAboveGround = 0.08f;
        private const float LineWidth = 0.07f;

        private static readonly Color AllowedColor = new Color(0.6f, 1f, 0.65f, 0.95f);
        private static readonly Color RefusedColor = new Color(1f, 0.45f, 0.35f, 0.95f);
        private static readonly Color TargetColor = new Color(0.55f, 0.8f, 1f, 0.8f);

        private LineRenderer _groundLine;
        private LineRenderer _targetLine;
        private Material _material;
        private GameObject _changedPiece;

        /// <summary>The ring of the game always has the same size, so it would be wrong.</summary>
        public void HideNormalPreview(GameObject heldPiece)
        {
            if (heldPiece == _changedPiece)
            {
                return;
            }

            _changedPiece = heldPiece;
            foreach (Renderer renderer in heldPiece.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = false;
            }
        }

        public void Show(BrushShape shape, float targetHeight, bool isAllowed, bool hasTargetHeight)
        {
            _groundLine = _groundLine != null ? _groundLine : CreateLine("Ground");
            _targetLine = _targetLine != null ? _targetLine : CreateLine("Target");
            List<Vector2> outline = shape.Outline();
            Draw(_groundLine, outline.ConvertAll(point => OnGround(point, targetHeight)), isAllowed ? AllowedColor : RefusedColor);
            Draw(_targetLine, outline.ConvertAll(point => new Vector3(point.x, targetHeight + shape.RiseAt(point) + HeightAboveGround, point.y)), TargetColor);
            _targetLine.enabled = hasTargetHeight;
        }

        public void Hide()
        {
            foreach (LineRenderer line in new[] { _groundLine, _targetLine }.Where(line => line != null))
            {
                line.enabled = false;
            }
        }

        public void Dispose()
        {
            foreach (LineRenderer line in new[] { _groundLine, _targetLine }.Where(line => line != null))
            {
                Object.Destroy(line.gameObject);
            }

            Object.Destroy(_material);
        }

        private static Vector3 OnGround(Vector2 point, float heightWhenUnknown)
        {
            bool isKnown = Heightmap.GetHeight(new Vector3(point.x, 0f, point.y), out float height);
            return new Vector3(point.x, (isKnown ? height : heightWhenUnknown) + HeightAboveGround, point.y);
        }

        private static void Draw(LineRenderer line, List<Vector3> points, Color color)
        {
            line.positionCount = points.Count;
            line.SetPositions(points.ToArray());
            line.startColor = color;
            line.endColor = color;
            line.enabled = true;
        }

        private LineRenderer CreateLine(string lineName)
        {
            _material = _material != null ? _material : new Material(Shader.Find("Sprites/Default"));
            LineRenderer line = new GameObject($"RyfylkiBuildingTools_Hoe{lineName}").AddComponent<LineRenderer>();
            line.sharedMaterial = _material;
            line.useWorldSpace = true;
            line.loop = true;
            line.widthMultiplier = LineWidth;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}

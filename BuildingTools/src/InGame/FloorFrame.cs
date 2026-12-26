using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>Converts between the world and the flat floor plan, whose grid follows the held piece.</summary>
    internal readonly struct FloorFrame
    {
        public FloorFrame(Vector3 origin, Quaternion rotation)
        {
            Origin = origin;
            Rotation = rotation;
        }

        public Vector3 Origin { get; }

        public Quaternion Rotation { get; }

        public FloorFrame AtHeight(float height) => new FloorFrame(new Vector3(Origin.x, height, Origin.z), Rotation);

        public Vector2 ToPlan(Vector3 worldPosition)
        {
            Vector3 local = Quaternion.Inverse(Rotation) * (worldPosition - Origin);
            return new Vector2(local.x, local.z);
        }

        public Vector3 ToWorld(Vector2 planPosition, float heightAboveOrigin = 0f)
        {
            return Origin + (Rotation * new Vector3(planPosition.x, heightAboveOrigin, planPosition.y));
        }
    }
}

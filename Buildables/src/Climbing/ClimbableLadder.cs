using System.Collections.Generic;
using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>A ladder that can be climbed. Its position is the middle of the bottom, and it is climbed from +Z.</summary>
    internal sealed class ClimbableLadder : MonoBehaviour, Hoverable, Interactable
    {
        /// <summary>A trapdoor between two ladders lifts the upper one a little.</summary>
        private const float LargestGap = 0.35f;

        private const float SameDirection = 0.95f;

        /// <summary>The upward part of the direction. About 70 degrees from upright.</summary>
        private const float FlattestSlope = 0.35f;

        private static readonly List<ClimbableLadder> s_ladders = new List<ClimbableLadder>();

        public float Length { get; set; }

        /// <summary>True when something is behind the ladder, such as the scaffolding.</summary>
        public bool IsOneSided { get; set; }

        /// <summary>The lower end, also when the ladder is turned upside down.</summary>
        public Vector3 Bottom => IsUpsideDown ? transform.position + (transform.up * Length) : transform.position;

        /// <summary>Along the ladder, and never downwards.</summary>
        public Vector3 Up => IsUpsideDown ? -transform.up : transform.up;

        public bool IsTooFlat => Up.y < FlattestSlope;

        private bool IsUpsideDown => transform.up.y < 0f;

        public Vector3 Top => Bottom + (Up * Length);

        public ClimbableLadder FindAbove(Vector3 outward) => s_ladders.Find(ladder => Continues(this, ladder) && ladder.CanBeClimbedFrom(outward));

        public ClimbableLadder FindBelow(Vector3 outward) => s_ladders.Find(ladder => Continues(ladder, this) && ladder.CanBeClimbedFrom(outward));

        public float HeightOf(Vector3 position) => Vector3.Dot(position - Bottom, Up);

        public string GetHoverText() => Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Climb");

        public string GetHoverName() => "Ladder";

        public float GetHoverOffset() => 0f;

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (!hold && user is Player player && player == Player.m_localPlayer)
            {
                Climber.Start(player, this);
            }

            // Prevents the reaching animation of the game.
            return false;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        private static bool Continues(ClimbableLadder lower, ClimbableLadder upper) => lower != upper && Vector3.Distance(lower.Top, upper.Bottom) < LargestGap && Vector3.Dot(lower.Up, upper.Up) > SameDirection;

        private bool CanBeClimbedFrom(Vector3 outward)
        {
            float likeness = Vector3.Dot(transform.forward, outward);
            return IsOneSided ? likeness > SameDirection : Mathf.Abs(likeness) > SameDirection;
        }

        private void Awake()
        {
            // The piece in the player's hand is no ladder to climb.
            ZNetView view = GetComponentInParent<ZNetView>();
            if (view != null && view.IsValid())
            {
                s_ladders.Add(this);
            }
        }

        private void OnDestroy() => s_ladders.Remove(this);
    }
}

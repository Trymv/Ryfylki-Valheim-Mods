using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>A few steps, and a jump when it goes up, to places that the maps of the game do not know, such as the top of a wall.</summary>
    internal sealed class ShortStep
    {
        private const float NearEnough = 0.25f;
        private const float HeightNearEnough = 0.5f;
        private const float HeightToJump = 0.35f;
        private const float DistanceToJump = 1.6f;
        private const float HeightOfJump = 0.35f;
        private const float SpeedOfJump = 2.5f;
        private const float SamePlaceDistance = 0.1f;

        /// <summary>After this time the settler is put there.</summary>
        private const float LongestSeconds = 3f;

        private Vector3 _place;
        private float _seconds;

        /// <summary>Call this in every update.</summary>
        /// <returns>True when the settler is there.</returns>
        public bool GoTo(SettlerMind mind, Vector3 place, float dt)
        {
            _seconds = Vector3.Distance(place, _place) < SamePlaceDistance ? _seconds + dt : 0f;
            _place = place;
            Vector3 way = place - mind.transform.position;
            float height = way.y;
            way.y = 0f;
            if (way.magnitude < NearEnough && Mathf.Abs(height) < HeightNearEnough)
            {
                _seconds = 0f;
                mind.Stop();
                return true;
            }

            if (_seconds > LongestSeconds)
            {
                _seconds = 0f;
                mind.Body.PutAt(place);
                return true;
            }

            bool mustJump = height > HeightToJump;
            if (!mustJump)
            {
                mind.Stroll();
            }

            if (mustJump && way.magnitude < DistanceToJump)
            {
                // The jump of the game goes too far for the top of a wall.
                mind.Body.Glide(place, HeightOfJump, SpeedOfJump);
                return false;
            }

            mind.MoveTowards(way, false);

            return false;
        }
    }
}

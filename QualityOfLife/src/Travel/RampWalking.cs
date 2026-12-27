using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>
    /// Carries the player over the even slope of stairs and ladder stairs, where the game pushes them against every step.
    /// Meanwhile the player does not collide with that piece, or the steps would still stop them.
    /// </summary>
    internal static class RampWalking
    {
        private const float SearchRadius = 1.2f;
        private const float HighestStepUp = 0.5f;
        private const float StickToRamp = 0.4f;
        private const float FirstContact = 0.06f;
        private const float Blocked = 0.03f;
        private const float FastestVertical = 6f;
        private const float FastestCorrection = 8f;
        private const float FastestRiseInGame = 3f;
        private const float SecondsAfterJump = 0.4f;
        private const float SecondsToKeep = 0.15f;
        private const int MostKnownColliders = 2000;

        private static readonly Collider[] s_found = new Collider[256];
        private static readonly Dictionary<Collider, StairRamp> s_ramps = new Dictionary<Collider, StairRamp>();
        private static readonly Dictionary<Piece, StairRamp> s_measured = new Dictionary<Piece, StairRamp>();
        private static readonly HashSet<Collider> s_ignored = new HashSet<Collider>();
        private static readonly HashSet<string> s_logged = new HashSet<string>();
        private static CapsuleCollider s_body;
        private static float s_lastWalk;
        private static float s_expectedHeight;
        private static Vector3 s_velocityBefore;
        private static int s_pieceLayers;

        private static int PieceLayers => s_pieceLayers != 0 ? s_pieceLayers : s_pieceLayers = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");

        private static bool IsOnRamp => s_ignored.Count > 0;

        /// <summary>Collisions come back when the player has left in any way, such as by jumping, swimming or a portal.</summary>
        public static void Update()
        {
            if (IsOnRamp && Time.time - s_lastWalk > SecondsToKeep)
            {
                Leave();
            }
        }

        public static void Leave()
        {
            if (s_body != null)
            {
                foreach (Collider part in s_ignored.Where(part => part != null))
                {
                    Physics.IgnoreCollision(s_body, part, false);
                }
            }

            s_ignored.Clear();
        }

        /// <summary>Null for a collider that is not part of stairs with an even slope.</summary>
        public static StairRamp RampOf(Collider part)
        {
            if (s_ramps.TryGetValue(part, out StairRamp known))
            {
                return known;
            }

            if (s_ramps.Count > MostKnownColliders)
            {
                s_ramps.Clear();
                s_measured.Clear();
            }

            Piece piece = StairWalking.StairsOf(part);
            StairRamp ramp = null;
            if (piece != null && !s_measured.TryGetValue(piece, out ramp))
            {
                ramp = StairRamp.Measure(piece);
                LogOnce(Utils.GetPrefabName(piece.gameObject), ramp);
                s_measured[piece] = ramp;
            }

            s_ramps[part] = ramp;
            return ramp;
        }

        private static void LogOnce(string piece, StairRamp ramp)
        {
            if (s_logged.Add(piece))
            {
                QualityOfLifePlugin.Log.LogInfo(ramp == null ? $"Stairs {piece}: no even slope." : $"Stairs {piece}: rises {ramp.Slope:0.00} m for each metre.");
            }
        }

        /// <summary>Before the game moves the player.</summary>
        public static void Prepare(Player player)
        {
            if (GameAccess.TimeSinceJump(player) <= SecondsAfterJump)
            {
                // Otherwise the speed of the jump would be taken away below.
                Leave();
            }

            Rigidbody body = GameAccess.Body(player);
            s_velocityBefore = body.linearVelocity;
            if (IsOnRamp)
            {
                s_velocityBefore.y = 0f;
                body.linearVelocity = s_velocityBefore;
            }
        }

        /// <summary>
        /// The change of speed that the game has ordered in this step. The physics engine adds it later to whatever speed is
        /// set here, so it has to be taken off first.
        /// </summary>
        private static Vector3 OrderedChange(Player player)
        {
            Vector3 wanted = GameAccess.CurrentVelocity(player);
            wanted.y = Mathf.Min(s_velocityBefore.y, FastestRiseInGame);
            return wanted - s_velocityBefore;
        }

        /// <summary>True when the player is on such a slope and was moved along it.</summary>
        public static bool TryWalk(Player player, float seconds)
        {
            // A player who falls onto the steps lands in the normal way first, with the damage that gives.
            bool canWalk = (IsOnRamp || player.IsOnGround()) && GameAccess.TimeSinceJump(player) > SecondsAfterJump && !player.IsAttached() && !player.InDodge() && !player.IsTeleporting() && !player.IsDebugFlying();
            List<StairRamp> ramps = canWalk ? FindRamps(player) : new List<StairRamp>();
            if (ramps.Count == 0)
            {
                Leave();
                return false;
            }

            Rigidbody body = GameAccess.Body(player);
            CapsuleCollider capsule = GameAccess.Capsule(player);
            Vector3 wanted = GameAccess.CurrentVelocity(player);
            Vector3 level = new Vector3(wanted.x, 0f, wanted.z);
            float steepest = ramps.Max(ramp => ramp.Slope);
            level *= Mathf.Min(1f, FastestVertical / Mathf.Max(0.01f, level.magnitude * steepest));

            // Where the next piece begins, the higher of the two slopes counts.
            Vector3 next = player.transform.position + (level * seconds);
            float height = player.transform.position.y;
            List<float> heights = ramps.Select(ramp => (IsOver: ramp.TryFindHeight(next, capsule.radius, out float found), Height: found)).Where(ramp => ramp.IsOver).Select(ramp => ramp.Height).ToList();
            bool isLeaving = heights.Count == 0;
            height = isLeaving ? height : heights.Max();
            level.y = Mathf.Clamp((height - player.transform.position.y) / seconds, -FastestCorrection, FastestCorrection);
            body.linearVelocity = level - OrderedChange(player);
            body.useGravity = isLeaving;
            s_expectedHeight = player.transform.position.y + (level.y * seconds);
            Ignore(capsule, ramps);
            KeepOnGround(player, ramps[0]);
            s_lastWalk = Time.time;
            return true;
        }

        private static void KeepOnGround(Player player, StairRamp ramp)
        {
            // Otherwise a ship that the player came from would still pull them along.
            GameAccess.GroundBody(player) = null;
            GameAccess.GroundCollider(player) = ramp.Parts[0];
            GameAccess.TimeSinceGround(player) = 0f;
            GameAccess.GroundNormal(player) = Vector3.up;
            GameAccess.HighestAltitude(player) = player.transform.position.y;
        }

        private static List<StairRamp> FindRamps(Player player)
        {
            Vector3 feet = player.transform.position;
            float radius = GameAccess.Capsule(player).radius;

            // On the way down the floor stops the player before the slope ends.
            bool isStoppedByFloor = feet.y > s_expectedHeight + Blocked;
            float above = IsOnRamp && !isStoppedByFloor ? StickToRamp : FirstContact;
            int count = Physics.OverlapSphereNonAlloc(feet, SearchRadius, s_found, PieceLayers, QueryTriggerInteraction.Ignore);
            HashSet<StairRamp> ramps = new HashSet<StairRamp>();
            for (int i = 0; i < count; i++)
            {
                StairRamp ramp = RampOf(s_found[i]);
                bool isClose = ramp != null && ramp.Exists && ramp.TryFindHeight(feet, radius, out float height) && feet.y > height - HighestStepUp && feet.y < height + above;
                if (isClose)
                {
                    ramps.Add(ramp);
                }
            }

            return ramps.ToList();
        }

        private static void Ignore(CapsuleCollider capsule, List<StairRamp> ramps)
        {
            if (s_body != capsule)
            {
                Leave();
                s_body = capsule;
            }

            HashSet<Collider> wanted = new HashSet<Collider>(ramps.SelectMany(ramp => ramp.Parts).Where(part => part != null && part.enabled && part.gameObject.activeInHierarchy));
            foreach (Collider part in s_ignored.Where(part => part != null && !wanted.Contains(part)))
            {
                Physics.IgnoreCollision(capsule, part, false);
            }

            foreach (Collider part in wanted.Where(part => !s_ignored.Contains(part)))
            {
                Physics.IgnoreCollision(capsule, part, true);
            }

            s_ignored.Clear();
            s_ignored.UnionWith(wanted);
        }
    }
}

using UnityEngine;

namespace RyfylkiBuildables.Climbing
{
    /// <summary>Moves the local player along a ladder instead of the game's walking and falling.</summary>
    internal static class Climber
    {
        private const float DistanceToLadder = 0.42f;
        private const float LongestReach = 2.5f;

        /// <summary>The hands need the last rungs, so the feet stop a bit below the top.</summary>
        private const float FeetBelowTop = 0.3f;

        /// <summary>Coming from above, the player starts with the upper body above the floor.</summary>
        private const float StartBelowTop = 0.9f;

        /// <summary>The upward part of the direction to the front. Smaller ones are not worth walking around the ladder for.</summary>
        private const float SmallestLean = 0.1f;

        private const float FastestMove = 6f;
        private const float StepOffSpeed = 4.5f;
        private const float LongestStepOff = 1.2f;
        private const float DegreesPerSecond = 540f;
        private const float CloseEnough = 0.03f;

        private static ClimbableLadder s_ladder;
        private static Vector3 s_outward;
        private static float s_height;
        private static float s_wantedDirection;
        private static bool s_isFast;
        private static Vector3? s_stepOffTo;
        private static float s_stepOffTime;

        public static bool IsClimbing { get; private set; }

        /// <summary>The ladder in use, or null.</summary>
        public static ClimbableLadder Ladder => IsClimbing ? s_ladder : null;

        public static int LastUseFrame { get; private set; }

        private static BuildableOptions Options => BuildablesPlugin.Options;

        private static Vector3 PlaceOnLadder => PlaceAt(s_height);

        public static bool IsClimber(Character character) => IsClimbing && character == Player.m_localPlayer;

        public static void Start(Player player, ClimbableLadder aimedLadder)
        {
            LastUseFrame = Time.frameCount;
            if (IsClimbing || TrapdoorPass.IsPassing || !CanStart(player, aimedLadder))
            {
                return;
            }

            Vector3 feet = player.transform.position;
            if (!ChooseSide(aimedLadder, feet))
            {
                player.Message(MessageHud.MessageType.Center, "Something is in the way");
                return;
            }

            s_ladder = aimedLadder;
            ChooseHeight(feet);
            s_stepOffTo = null;
            s_wantedDirection = 0f;
            IsClimbing = true;
            BodyControl.Take(player);
            if (!player.InPlaceMode())
            {
                player.HideHandItems();
            }
        }

        /// <summary>To a floor that is close enough, otherwise the player falls.</summary>
        public static void StepOff(Player player)
        {
            LastUseFrame = Time.frameCount;
            if (s_stepOffTo == null && !TryStepOff(player, -Options.StepDistance.Value, Options.StepDistance.Value, false))
            {
                Stop();
            }
        }

        /// <param name="direction">1 is up and -1 is down.</param>
        public static void SetControls(float direction, bool isFast, bool isLettingGo)
        {
            if (!IsClimbing)
            {
                return;
            }

            s_wantedDirection = direction;
            s_isFast = isFast;
            if (isLettingGo)
            {
                Stop();
            }
        }

        public static void Stop()
        {
            if (!IsClimbing)
            {
                return;
            }

            IsClimbing = false;
            s_ladder = null;
            Player player = Player.m_localPlayer;
            if (player != null)
            {
                BodyControl.Release(player, Vector3.zero);
                ClimbingPose.ShareStop(player);
            }
        }

        /// <summary>Called in every physics step instead of the game's own movement.</summary>
        public static void Move(Player player, float deltaTime)
        {
            if (!CanContinue(player))
            {
                Stop();
                return;
            }

            BodyControl.StandStill(player);
            if (s_stepOffTo == null)
            {
                Climb(player, deltaTime);
            }

            if (s_stepOffTo != null)
            {
                MoveToFloor(player, deltaTime);
            }
            else if (IsClimbing)
            {
                BodyControl.MoveTowards(player, PlaceOnLadder, FastestMove, deltaTime);
                ClimbingPose.Share(player, s_ladder, s_outward);
            }

            Turn(player, deltaTime);
        }

        private static bool CanStart(Player player, ClimbableLadder ladder)
        {
            if (player.IsDead() || player.IsTeleporting() || player.IsAttached() || player.IsDebugFlying() || player.InIntro())
            {
                return false;
            }

            if (ladder.IsTooFlat)
            {
                player.Message(MessageHud.MessageType.Center, "The ladder lies too flat for climbing");
                return false;
            }

            Vector3 distance = player.transform.position - StartOn(ladder, player.transform.position);
            if (new Vector2(distance.x, distance.z).magnitude > LongestReach)
            {
                player.Message(MessageHud.MessageType.Center, "Too far away");
                return false;
            }

            return true;
        }

        /// <summary>The part of the ladder that is level with the feet, or as close to that as it reaches.</summary>
        private static Vector3 StartOn(ClimbableLadder ladder, Vector3 feet)
        {
            return ladder.Bottom + (ladder.Up * Mathf.Clamp(LevelHeight(ladder, feet), 0f, Mathf.Max(0f, ladder.Length - StartBelowTop)));
        }

        /// <summary>How far along the ladder it is as high as the feet, which is more than the height when the ladder leans.</summary>
        private static float LevelHeight(ClimbableLadder ladder, Vector3 feet) => (feet.y - ladder.Bottom.y) / ladder.Up.y;

        private static bool CanContinue(Player player)
        {
            bool isPossible = !player.IsDead() && !player.IsTeleporting() && !player.IsDebugFlying() && !GameAccess.IsAttached(player);
            return isPossible && (s_ladder != null || s_stepOffTo != null);
        }

        /// <summary>The better side, or the other one when there is a wall.</summary>
        private static bool ChooseSide(ClimbableLadder ladder, Vector3 feet)
        {
            Vector3 better = FindBetterSide(ladder, feet);
            Vector3 place = StartOn(ladder, feet);
            bool isBetterFree = IsSideFree(ladder, place, better);
            s_outward = isBetterFree ? better : -better;
            return isBetterFree || (!ladder.IsOneSided && IsSideFree(ladder, place, s_outward));
        }

        private static bool IsSideFree(ClimbableLadder ladder, Vector3 place, Vector3 side)
        {
            return ClimbSpace.IsChestFree(HatchPassage.MoveInto(place + (side * DistanceToLadder), ladder.Up), ladder.Up);
        }

        /// <summary>The upper side of a leaning ladder, then the side with a trapdoor, and otherwise the side of the player.</summary>
        private static Vector3 FindBetterSide(ClimbableLadder ladder, Vector3 feet)
        {
            Vector3 front = ladder.transform.forward;
            if (ladder.IsOneSided)
            {
                return front;
            }

            bool isLeaning = Mathf.Abs(front.y) > SmallestLean;
            if (isLeaning)
            {
                return front.y > 0f ? front : -front;
            }

            Vector3 sideOfPlayer = Vector3.Dot(feet - ladder.Bottom, front) >= 0f ? front : -front;
            return HatchPassage.FindSide(ladder, feet) ?? sideOfPlayer;
        }

        /// <summary>At the height of the player, also when the aimed ladder is another one in the same row.</summary>
        private static void ChooseHeight(Vector3 feet)
        {
            s_height = LevelHeight(s_ladder, feet);
            UseLadderAtHeight();
            float highest = s_ladder.FindAbove(s_outward) == null ? s_ladder.Length - StartBelowTop : s_ladder.Length;
            s_height = Mathf.Clamp(s_height, 0f, Mathf.Max(0f, highest));
        }

        /// <summary>
        /// Continues on the ladder above or below when the height is outside this one. The height is kept inside the new ladder,
        /// or the small gap between two ladders would send the player back and forth.
        /// </summary>
        private static void UseLadderAtHeight()
        {
            bool isGoingUp = s_height > s_ladder.Length;
            ClimbableLadder next = FindNextLadder();
            while (next != null)
            {
                float height = next.HeightOf(s_ladder.Bottom + (s_ladder.Up * s_height));
                s_height = isGoingUp ? Mathf.Max(0f, height) : Mathf.Min(next.Length, height);
                s_ladder = next;
                next = FindNextLadder();
            }
        }

        private static ClimbableLadder FindNextLadder()
        {
            if (s_height > s_ladder.Length)
            {
                return s_ladder.FindAbove(s_outward);
            }

            return s_height < 0f ? s_ladder.FindBelow(s_outward) : null;
        }

        private static Vector3 PlaceAt(float height)
        {
            return HatchPassage.MoveInto(s_ladder.Bottom + (s_ladder.Up * height) + (s_outward * DistanceToLadder), s_ladder.Up);
        }

        private static void Climb(Player player, float deltaTime)
        {
            if (Mathf.Abs(s_wantedDirection) < 0.1f)
            {
                return;
            }

            float speed = Options.ClimbSpeed.Value * (s_isFast ? Options.FastClimbFactor.Value : 1f);
            float next = s_height + (s_wantedDirection * speed * deltaTime);
            if (s_wantedDirection > 0f)
            {
                ClimbUp(player, next);
            }
            else
            {
                ClimbDown(player, next);
            }
        }

        private static void ClimbUp(Player player, float next)
        {
            if (FindNewObstacle(next) != null)
            {
                return;
            }

            float highest = s_ladder.Length - FeetBelowTop;
            if (next < highest || s_ladder.FindAbove(s_outward) != null)
            {
                s_height = next;
                UseLadderAtHeight();
                return;
            }

            s_height = Mathf.Max(s_height, highest);
            TryStepOff(player, -FeetBelowTop, Options.StepDistance.Value, true);
        }

        private static void ClimbDown(Player player, float next)
        {
            Collider obstacle = FindNewObstacle(next);
            bool isAtBottom = next <= 0f && s_ladder.FindBelow(s_outward) == null;
            if (obstacle == null && !isAtBottom)
            {
                s_height = next;
                UseLadderAtHeight();
                return;
            }

            bool isOnClosedTrapdoor = obstacle != null && obstacle.GetComponentInParent<Door>() != null;
            if (!isOnClosedTrapdoor)
            {
                TryStepOff(player, -Options.StepDistance.Value, FeetBelowTop, false);
            }
        }

        /// <summary>Things that the player is already inside of do not count, or nobody could climb out of them.</summary>
        private static Collider FindNewObstacle(float height)
        {
            Collider obstacle = ClimbSpace.FindObstacle(PlaceAt(height), s_ladder.Up);
            return obstacle != null && ClimbSpace.FindObstacle(PlaceOnLadder, s_ladder.Up) == null ? obstacle : null;
        }

        private static bool TryStepOff(Player player, float lowest, float highest, bool isAtTop)
        {
            Vector3 ladder = s_ladder.Bottom + (s_ladder.Up * s_height);
            s_stepOffTo = ClimbSpace.FindStandingPlace(ladder, player.transform.position, s_outward, lowest, highest, isAtTop);
            s_stepOffTime = 0f;
            if (s_stepOffTo != null)
            {
                ClimbingPose.ShareStop(player);
            }

            return s_stepOffTo != null;
        }

        /// <summary>Up beside the floor first, then onto it.</summary>
        private static void MoveToFloor(Player player, float deltaTime)
        {
            Vector3 floor = s_stepOffTo.Value;
            Vector3 position = GameAccess.Body(player).position;
            s_stepOffTime += deltaTime;
            if (Vector3.Distance(position, floor) < CloseEnough || s_stepOffTime > LongestStepOff)
            {
                GameAccess.Body(player).position = floor;
                player.transform.position = floor;
                Stop();
                return;
            }

            bool mustRise = floor.y - position.y > CloseEnough;
            Vector3 above = new Vector3(floor.x, position.y, floor.z);
            bool mustGoSideways = !mustRise && Vector3.Distance(position, above) > CloseEnough;
            Vector3 straightUp = new Vector3(position.x, floor.y, position.z);
            Vector3 sidewaysOrDown = mustGoSideways ? above : floor;
            BodyControl.MoveTowards(player, mustRise ? straightUp : sidewaysOrDown, StepOffSpeed, deltaTime);
        }

        /// <summary>Towards the ladder and along it, so that the whole body leans with the ladder. Upright again when stepping off.</summary>
        private static void Turn(Player player, float deltaTime)
        {
            if (!IsClimbing)
            {
                return;
            }

            bool isOnLadder = s_stepOffTo == null;
            Vector3 toLadder = isOnLadder ? -s_outward : Vector3.ProjectOnPlane(-s_outward, Vector3.up);
            Quaternion wanted = Quaternion.LookRotation(toLadder, isOnLadder ? s_ladder.Up : Vector3.up);
            player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, wanted, DegreesPerSecond * deltaTime);
        }
    }
}

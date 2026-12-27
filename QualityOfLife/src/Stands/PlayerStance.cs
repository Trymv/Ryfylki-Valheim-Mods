using System;
using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>Freezes the body of a stand in an animation of the player.</summary>
    internal static class PlayerStance
    {
        private const float SettleStep = 0.25f;
        private const int SettleSteps = 40;
        private const float KickStep = 0.03f;
        private const int KickSteps = 45;
        private const float LeastKickHeight = 0.2f;
        private static RuntimeAnimatorController s_animations;

        /// <summary>The same stance as a player has with these weapons, relaxed or on guard.</summary>
        public static void Hold(Animator animator, ItemDrop.ItemData main, ItemDrop.ItemData off, bool isOnGuard)
        {
            if (!TryPrepare(animator, StateOf(main, off)))
            {
                return;
            }

            string drawing = main?.m_shared.m_attack.m_drawAnimationState;
            if (isOnGuard && !string.IsNullOrEmpty(drawing))
            {
                animator.SetBool(drawing, true);
                animator.SetFloat("drawpercent", 1f);
            }
            else if (isOnGuard)
            {
                animator.SetBool("blocking", true);
            }

            Run(animator, SettleStep, SettleSteps);
        }

        /// <summary>Plays the kick once to find when the foot is highest, and then again up to there.</summary>
        public static void Kick(Animator animator)
        {
            if (!TryStartKick(animator))
            {
                return;
            }

            float ground = HighestFoot(animator);
            float highest = 0f;
            int highestStep = 0;
            for (int step = 1; step <= KickSteps; step++)
            {
                animator.Update(KickStep);
                float height = HighestFoot(animator) - ground;
                if (height > highest)
                {
                    highest = height;
                    highestStep = step;
                }
            }

            if (highest < LeastKickHeight)
            {
                QualityOfLifePlugin.Log.LogWarning($"The kick of the armour stand only came {highest:0.00} m up.");
            }

            TryStartKick(animator);
            Run(animator, KickStep, highestStep);
        }

        private static bool TryStartKick(Animator animator)
        {
            if (!TryPrepare(animator, ItemDrop.ItemData.AnimationState.Unarmed))
            {
                return false;
            }

            Run(animator, SettleStep, SettleSteps);
            animator.SetTrigger("unarmed_kick");
            return true;
        }

        private static bool TryPrepare(Animator animator, ItemDrop.ItemData.AnimationState state)
        {
            if (s_animations == null && Game.instance != null && Game.instance.m_playerPrefab != null)
            {
                s_animations = Game.instance.m_playerPrefab.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
            }

            if (s_animations == null)
            {
                return false;
            }

            // Without this, a stance that was held before would not end.
            animator.runtimeAnimatorController = null;
            animator.runtimeAnimatorController = s_animations;
            animator.applyRootMotion = false;
            animator.fireEvents = false;
            animator.speed = 1f;

            // It is on from the start, and lets the player get up from a bed.
            animator.SetBool("wakeup", false);
            animator.SetBool("onGround", true);
            animator.SetFloat("statef", (int)state);
            animator.SetInteger("statei", (int)state);
            return true;
        }

        private static void Run(Animator animator, float step, int count)
        {
            for (int i = 0; i < count; i++)
            {
                animator.Update(step);
            }
        }

        private static float HighestFoot(Animator animator) => Math.Max(HeightOf(animator, HumanBodyBones.LeftFoot), HeightOf(animator, HumanBodyBones.RightFoot));

        private static float HeightOf(Animator animator, HumanBodyBones bone)
        {
            Transform foot = animator.GetBoneTransform(bone);
            return foot == null ? 0f : foot.position.y;
        }

        /// <summary>The same choice as the game makes for a player.</summary>
        private static ItemDrop.ItemData.AnimationState StateOf(ItemDrop.ItemData main, ItemDrop.ItemData off)
        {
            if (off != null)
            {
                return off.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch ? ItemDrop.ItemData.AnimationState.LeftTorch : off.m_shared.m_animationState;
            }

            return main?.m_shared.m_animationState ?? ItemDrop.ItemData.AnimationState.Unarmed;
        }
    }
}

using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>The private parts of the game that this mod uses, in one place so an update of the game is easy to check.</summary>
    internal static class GameAccess
    {
        public static readonly Func<Player, bool> CanTakeInput = AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "TakeInput"));

        public static readonly AccessTools.FieldRef<Player, bool> IsCrouchSwitchedOn = AccessTools.FieldRefAccess<Player, bool>("m_crouchToggled");
        public static readonly AccessTools.FieldRef<Player, bool> IsFlying = AccessTools.FieldRefAccess<Player, bool>("m_debugFly");
        public static readonly AccessTools.FieldRef<Character, Vector3> Velocity = AccessTools.FieldRefAccess<Character, Vector3>("m_currentVel");
        public static readonly AccessTools.FieldRef<Character, Rigidbody> Body = AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");
        public static readonly AccessTools.FieldRef<MonsterAI, Character> TargetCreature = AccessTools.FieldRefAccess<MonsterAI, Character>("m_targetCreature");
        public static readonly AccessTools.FieldRef<MonsterAI, StaticTarget> TargetBuilding = AccessTools.FieldRefAccess<MonsterAI, StaticTarget>("m_targetStatic");

        private static readonly MethodInfo s_mapPoint = AccessTools.Method(typeof(Minimap), "ScreenToWorldPoint");
        private static readonly MethodInfo s_closestPin = AccessTools.Method(typeof(Minimap), "GetClosestPin");
        private static readonly MethodInfo s_pinRadius = AccessTools.PropertyGetter(typeof(Minimap), "PinInteractRadius");
        private static readonly MethodInfo s_listContainsId = AccessTools.Method(typeof(ZNet), "ListContainsId");
        private static readonly MethodInfo s_rescaleDay = AccessTools.Method(typeof(EnvMan), "RescaleDayFraction");
        private static readonly MethodInfo s_skill = AccessTools.Method(typeof(Skills), "GetSkill");

        public static Vector3 MapPoint(Vector3 screenPosition) => (Vector3)s_mapPoint.Invoke(Minimap.instance, new object[] { screenPosition });

        public static Minimap.PinData PinAt(Vector3 worldPosition)
        {
            float radius = (float)s_pinRadius.Invoke(Minimap.instance, null);
            return (Minimap.PinData)s_closestPin.Invoke(Minimap.instance, new object[] { worldPosition, radius, true });
        }

        /// <summary>Knows that the same Steam player can be written both with and without the name of the platform.</summary>
        public static bool ListContains(SyncedList list, string playerId) => (bool)s_listContainsId.Invoke(ZNet.instance, new object[] { list, playerId });

        /// <summary>The clock of the game runs faster at night. This gives the place of the sun for a part of the day.</summary>
        public static float SunPosition(float dayFraction) => (float)s_rescaleDay.Invoke(EnvMan.instance, new object[] { dayFraction });

        public static Skills.Skill Skill(Player player, Skills.SkillType type) => (Skills.Skill)s_skill.Invoke(player.GetSkills(), new object[] { type });

        /// <summary>The network object is missing for a moment when something is destroyed.</summary>
        public static ZDO SavedData(Component component)
        {
            ZNetView view = component.GetComponent<ZNetView>();
            return view != null && view.IsValid() ? view.GetZDO() : null;
        }
    }
}

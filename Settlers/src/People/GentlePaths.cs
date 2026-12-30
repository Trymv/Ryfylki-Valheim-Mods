using HarmonyLib;
using UnityEngine;
using UnityEngine.AI;

namespace RyfylkiSettlers.People
{
    /// <summary>
    /// Everything in the game that walks finds ways over slopes of up to 85 degrees. Settlers get an own kind of walker that
    /// goes around steep hills and deep water.
    /// </summary>
    [HarmonyPatch(typeof(Pathfinding), "SetupAgents")]
    internal static class GentlePaths
    {
        /// <summary>The game uses the numbers up to 13. Room is left for new ones.</summary>
        private const Pathfinding.AgentType OwnType = (Pathfinding.AgentType)24;

        private const Pathfinding.AgentType OwnCartType = (Pathfinding.AgentType)25;

        private const Pathfinding.AgentType OwnClimberType = (Pathfinding.AgentType)26;

        private static bool s_isAdded;

        /// <summary>The numbers that Unity knows the own kinds by.</summary>
        private static int s_walkerId;
        private static int s_climberId;

        public static int CartTypeId { get; private set; }

        /// <summary>For somebody with a cart, who needs more room.</summary>
        public static Pathfinding.AgentType CartWalker => s_isAdded ? OwnCartType : Pathfinding.AgentType.HorseSize;

        /// <summary>For everyday walks. The same as the climber if this version of the game does not take the own kind.</summary>
        public static Pathfinding.AgentType Walker => s_isAdded ? OwnType : Climber;

        /// <summary>For the times when only a ladder or a steep hill leads home.</summary>
        public static Pathfinding.AgentType Climber => s_isAdded ? OwnClimberType : Pathfinding.AgentType.HumanoidNoSwim;

        /// <summary>In degrees. Roofs, stairs of 45 degrees and stepladders need the climber.</summary>
        private const float SteepestSlope = 40f;
        private const float SteepestSlopeForCart = 30f;
        private const float SteepestSlopeForClimber = 85f;

        /// <summary>In metres, half of the width. A gate of the game is 2 m wide.</summary>
        private const float Radius = 0.4f;
        private const float RadiusOfCart = 0.75f;

        /// <summary>Ladders are only 1 m wide.</summary>
        private const float RadiusOfClimber = 0.3f;

        /// <summary>In metres. Settlers swim where the water is only a bit deeper.</summary>
        private const float DeepestWading = 1f;

        public static bool IsOwn(Pathfinding.AgentType kind) => s_isAdded && (kind == OwnType || kind == OwnCartType || kind == OwnClimberType);

        public static int IdOf(Pathfinding.AgentType kind)
        {
            if (kind == OwnCartType)
            {
                return CartTypeId;
            }

            return kind == OwnClimberType ? s_climberId : s_walkerId;
        }

        /// <summary>The game makes the maps in the background, one small square at a time, and forgets those that nobody asked for.</summary>
        public static bool HasMap(Vector3 place, Pathfinding.AgentType kind)
        {
            const float near = 4f;
            return IsOnMap(place, kind, near);
        }

        /// <param name="distance">How far from the place the map may begin, in metres.</param>
        public static bool IsOnMap(Vector3 place, Pathfinding.AgentType kind, float distance)
        {
            return NavMesh.SamplePosition(place, out NavMeshHit _, distance, new NavMeshQueryFilter { agentTypeID = IdOf(kind), areaMask = NavMesh.AllAreas });
        }

        private static void Postfix(Pathfinding __instance)
        {
            s_isAdded = false;
            s_walkerId = Add(__instance, OwnType, Radius, SteepestSlope, true);
            s_climberId = Add(__instance, OwnClimberType, RadiusOfClimber, SteepestSlopeForClimber, true);
            CartTypeId = Add(__instance, OwnCartType, RadiusOfCart, SteepestSlopeForCart, false);
            s_isAdded = true;
        }

        /// <param name="knowsWater">Without this, the map leads over the ground of lakes as if they were dry.</param>
        /// <returns>The number that Unity gave it.</returns>
        private static int Add(Pathfinding pathfinding, Pathfinding.AgentType kind, float radius, float slope, bool knowsWater)
        {
            object settings = AccessTools.Method(typeof(Pathfinding), "AddAgent").Invoke(pathfinding, new object[] { kind, null });
            Traverse parts = Traverse.Create(settings);
            NavMeshBuildSettings build = parts.Field("m_build").GetValue<NavMeshBuildSettings>();
            build.agentHeight = 1.8f;
            build.agentClimb = 0.3f;
            build.agentRadius = radius;
            build.agentSlope = slope;
            parts.Field("m_build").SetValue(build);
            parts.Field("m_canSwim").SetValue(knowsWater);
            parts.Field("m_swimDepth").SetValue(knowsWater ? DeepestWading : 0f);
            return build.agentTypeID;
        }
    }
}

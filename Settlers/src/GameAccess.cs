using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiSettlers
{
    /// <summary>The private parts of the game that this mod uses, in one place so an update of the game is easy to check.</summary>
    internal static class GameAccess
    {
        public delegate bool SpawnPointCheck(SpawnSystem system, SpawnSystem.SpawnData spawn, ref Vector3 spawnPoint);

        public static readonly SpawnPointCheck IsSpawnPointGood = Method<SpawnPointCheck>(typeof(SpawnSystem), "IsSpawnPointGood");
        public static readonly Func<Player, bool> CanTakeInput = Method<Func<Player, bool>>(typeof(Player), "TakeInput");
        public static readonly Func<Container, bool> LoadChest = Method<Func<Container, bool>>(typeof(Container), "Load");

        public static readonly Func<ZoneSystem, Vector2s, bool> IsZoneGenerated = Method<Func<ZoneSystem, Vector2s, bool>>(typeof(ZoneSystem), "IsZoneGenerated");

        /// <summary>Loads the ground of a square, or keeps it. True when it was made now.</summary>
        public static readonly Func<ZoneSystem, Vector2s, bool> KeepZone = Method<Func<ZoneSystem, Vector2s, bool>>(typeof(ZoneSystem), "PokeLocalZone");
        public static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> FindObjectsIn = Method<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(typeof(ZDOMan), "FindObjects");
        public static readonly Func<CookingStation, bool> IsFireLit = Method<Func<CookingStation, bool>>(typeof(CookingStation), "IsFireLit");

        public static readonly Func<Vagon, GameObject, bool> CanAttachCart = Method<Func<Vagon, GameObject, bool>>(typeof(Vagon), "CanAttach");
        public static readonly Action<Vagon, GameObject> AttachCart = Method<Action<Vagon, GameObject>>(typeof(Vagon), "AttachTo");
        public static readonly Action<Vagon> DetachCart = Method<Action<Vagon>>(typeof(Vagon), "Detach");
        public static readonly AccessTools.FieldRef<Vagon, ConfigurableJoint> CartJoint = Field<Vagon, ConfigurableJoint>("m_attachJoin");
        public static readonly AccessTools.FieldRef<List<Vagon>> AllCarts = AccessTools.StaticFieldRefAccess<List<Vagon>>(AccessTools.DeclaredField(typeof(Vagon), "m_instances"));

        public static readonly AccessTools.FieldRef<Player, GameObject> HeldPiece = Field<Player, GameObject>("m_placementGhost");
        public static readonly AccessTools.FieldRef<MonsterAI, StaticTarget> TargetObject = Field<MonsterAI, StaticTarget>("m_targetStatic");
        public static readonly AccessTools.FieldRef<MonsterAI, Character> TargetCreature = Field<MonsterAI, Character>("m_targetCreature");
        public static readonly AccessTools.FieldRef<BaseAI, Character> CharacterOf = Field<BaseAI, Character>("m_character");
        public static readonly AccessTools.FieldRef<BaseAI, List<Vector3>> WayOf = Field<BaseAI, List<Vector3>>("m_path");
        public static readonly AccessTools.FieldRef<BaseAI, float> LastWaySearch = Field<BaseAI, float>("m_lastFindPathTime");
        public static readonly AccessTools.FieldRef<Fireplace, bool> IsWet = Field<Fireplace, bool>("m_wet");
        public static readonly AccessTools.FieldRef<Character, bool> IsDead = Field<Character, bool>("m_isDead");

        private static T Method<T>(Type type, string name)
            where T : Delegate
        {
            MethodInfo method = AccessTools.DeclaredMethod(type, name) ?? throw new MissingMethodException(type.Name, name);
            return AccessTools.MethodDelegate<T>(method);
        }

        private static AccessTools.FieldRef<TOwner, TValue> Field<TOwner, TValue>(string name) => AccessTools.FieldRefAccess<TOwner, TValue>(name);
    }
}

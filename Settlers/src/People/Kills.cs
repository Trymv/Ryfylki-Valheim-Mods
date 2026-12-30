using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>Where settlers killed monsters, so guards can fetch what the monsters drop. Only known on the computer that moves the settlers.</summary>
    internal static class Kills
    {
        /// <summary>Long enough for the rest of the fight and the way back.</summary>
        private const float SecondsToRemember = 300f;

        /// <summary>After this, other guards may also take what the killer left.</summary>
        private const float SecondsForKiller = 30f;

        /// <summary>A monster falls and rolls before the loot appears where the body ends up.</summary>
        private const float LootDistance = 10f;

        /// <summary>What appears later was dropped by a player.</summary>
        private const float SecondsForLoot = 15f;

        private static readonly List<Fight> s_fights = new List<Fight>();
        private static readonly Collider[] s_found = new Collider[256];

        /// <summary>Counts as a kill as soon as the monster is dead, also when poison or fire finishes it.</summary>
        public static void RememberHit(SettlerBody settler, Character monster)
        {
            Fight known = s_fights.Find(fight => fight.Monster == monster);
            if (known == null)
            {
                s_fights.Add(new Fight(settler, monster));
            }
            else
            {
                known.Killer = settler;
                known.Follow();
            }
        }

        /// <summary>What a player kills belongs to the player.</summary>
        public static void Forget(Character monster) => s_fights.RemoveAll(fight => fight.Monster == monster);

        /// <summary>Call this often, because a monster that is gone can no longer tell where it died.</summary>
        public static void Update()
        {
            s_fights.ForEach(fight => fight.Follow());
            s_fights.RemoveAll(fight => fight.IsOver);
        }

        /// <returns>What this guard may take around a place, the nearest first.</returns>
        public static List<ItemDrop> LootFor(SettlerBody guard, Vector3 place, float distance)
        {
            return s_fights
                .Where(fight => fight.IsWon && fight.MayTake(guard))
                .SelectMany(LootOf)
                .Distinct()
                .Where(item => Vector3.Distance(item.transform.position, place) <= distance)
                .OrderBy(item => Vector3.Distance(item.transform.position, place))
                .ToList();
        }

        private static List<ItemDrop> LootOf(Fight fight)
        {
            int count = Physics.OverlapSphereNonAlloc(fight.Place, LootDistance, s_found, LayerMask.GetMask("item"));
            return s_found.Take(count).Select(part => part.GetComponentInParent<ItemDrop>()).Where(item => item != null && IsLoot(item, fight)).Distinct().ToList();
        }

        /// <summary>Things that lay there before, and gear that a player lost, are not taken.</summary>
        private static bool IsLoot(ItemDrop item, Fight fight)
        {
            ZNetView view = item.GetComponent<ZNetView>();
            ItemDrop.ItemData data = item.m_itemData;
            long age = view == null || !view.IsValid() ? -1L : view.GetZDO().GetLong(ZDOVars.s_spawnTime) - fight.WorldTime;
            return view != null
                && view.IsValid()
                && !item.IsPiece()
                && data.m_crafterID == 0L
                && data.m_quality <= 1
                && age >= 0L
                && age <= System.TimeSpan.FromSeconds(SecondsForLoot).Ticks;
        }

        private sealed class Fight
        {
            private readonly long _tableId;
            private float _lastTime = Time.time;

            public Fight(SettlerBody killer, Character monster)
            {
                Killer = killer;
                Monster = monster;
                _tableId = killer.TableId;
                Place = monster.transform.position;
                WorldTime = ZNet.instance.GetTime().Ticks;
            }

            /// <summary>Can be gone.</summary>
            public SettlerBody Killer { get; set; }

            /// <summary>Null when it is dead and gone.</summary>
            public Character Monster { get; }

            /// <summary>Where the monster was last.</summary>
            public Vector3 Place { get; private set; }

            /// <summary>When the last hit was, in the unit that the game saves with each item.</summary>
            public long WorldTime { get; private set; }

            public bool IsWon => Monster == null || Monster.IsDead();

            public bool IsOver => Time.time - _lastTime > SecondsToRemember;

            /// <summary>While the monster lives, the loot must be newer than now.</summary>
            public void Follow()
            {
                if (!IsWon)
                {
                    Place = Monster.transform.position;
                    WorldTime = ZNet.instance.GetTime().Ticks;
                    _lastTime = Time.time;
                }
            }

            public bool MayTake(SettlerBody guard)
            {
                bool isKillerGone = Killer == null || Killer.IsDead();
                return Killer == guard || (guard.TableId == _tableId && (isKillerGone || Time.time - _lastTime > SecondsForKiller));
            }
        }
    }
}

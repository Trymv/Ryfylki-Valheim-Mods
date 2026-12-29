using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    internal static class MonsterSpawner
    {
        // The value the game itself saves for things that were made with cheats.
        private const int CheatedMark = 2;

        private const float WaterLevel = 30f;
        private const float DistanceInFront = 5f;
        private const float SpaceBetween = 1.5f;

        // Spreads any number of points evenly over a circle.
        private const float GoldenAngle = 137.508f;

        public static void Spawn(Player player, CatalogMonster monster, int count, int wantedStars, MonsterMood mood)
        {
            int stars = Mathf.Min(wantedStars, monster.MostStars);
            float circleRadius = SpaceBetween * Mathf.Sqrt(count);
            Vector3 centre = player.transform.position + (player.transform.forward * (DistanceInFront + circleRadius));
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, i * GoldenAngle, 0f) * Vector3.forward * (SpaceBetween * Mathf.Sqrt(i));
                SpawnOne(player, monster, FindGround(centre + offset), stars, mood);
            }

            string starText = stars < wantedStars ? $" with {stars} stars, which is the most it can have" : $" with {stars} stars";
            player.Message(MessageHud.MessageType.TopLeft, $"{monster.Name} x{count}{(wantedStars > 0 ? starText : string.Empty)}", 0, monster.Icon);
        }

        /// <summary>Removes monsters and animals without drops. Tamed ones, players and people on their side, such as settlers from another mod, stay.</summary>
        public static void RemoveNearby(Player player, float radius)
        {
            List<Character> monsters = Character.GetAllCharacters()
                .Where(character => character != null && !character.IsPlayer() && !character.IsTamed())
                .Where(character => character.GetFaction() != Character.Faction.TrainingDummy && character.GetFaction() != Character.Faction.Players)
                .Where(character => Vector3.Distance(character.transform.position, player.transform.position) <= radius)
                .Where(character => GameAccess.SavedData(character) != null).ToList();
            foreach (Character monster in monsters)
            {
                monster.GetComponent<ZNetView>().ClaimOwnership();
                ZNetScene.instance.Destroy(monster.gameObject);
            }

            player.Message(MessageHud.MessageType.Center, $"Removed {monsters.Count} monsters and animals");
        }

        private static void SpawnOne(Player player, CatalogMonster monster, Vector3 position, int stars, MonsterMood mood)
        {
            Vector3 towardsPlayer = player.transform.position - position;
            towardsPlayer.y = 0f;
            GameObject spawned = Object.Instantiate(monster.Prefab, position, Quaternion.LookRotation(towardsPlayer));
            Character character = spawned.GetComponent<Character>();
            ZDO savedData = GameAccess.SavedData(character);
            if (!PlayerProfile.s_bypassCheatChecks)
            {
                savedData.Set(ZDOVars.s_cheated, CheatedMark);
            }

            if (stars > 0)
            {
                character.SetLevel(stars + 1);
            }

            if (mood == MonsterMood.Peaceful)
            {
                savedData.Set(MonsterPeace.PeacefulMonsterKey, true);
            }
            else if (mood == MonsterMood.Tamed)
            {
                character.SetTamed(true);
            }
        }

        private static Vector3 FindGround(Vector3 position)
        {
            bool hasFloor = ZoneSystem.instance.FindFloor(position + (2f * Vector3.up), out float height);
            position.y = Mathf.Max(hasFloor ? height : position.y, WaterLevel - 1f) + 0.2f;
            return position;
        }
    }
}

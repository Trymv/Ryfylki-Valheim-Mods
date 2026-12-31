using RyfylkiSettlers.City;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    /// <summary>During a raid, or while enemies are in the town, everybody with a weapon can be told to fight for a while, and is stronger then.</summary>
    internal static class CallToArms
    {
        public const string Title = "Call to arms";

        private const double SecondsOfBell = 6d;

        private static double Now => ZNet.instance.GetTimeSeconds();

        public static bool IsActive(ITown town) => town != null && ArmsRules.SecondsLeft(town.Record.CalledToArmsAt, Now) > 0d;

        /// <returns>What the call adds to the health of a settler, or 0.</returns>
        public static float MoreHealthOf(SettlerBody body) => IsCalled(body) ? SettlersPlugin.Options.ArmsHealth.Value : 0f;

        /// <returns>1 for normal damage.</returns>
        public static float DamageFactorOf(SettlerBody body) => IsCalled(body) ? 1f + SettlersPlugin.Options.ArmsDamage.Value : 1f;

        /// <summary>For the bells, right after everybody was called.</summary>
        public static bool IsRinging(CommanderTable table)
        {
            double seconds = Now - table.Record.CalledToArmsAt;
            return seconds >= 0d && seconds < SecondsOfBell;
        }

        /// <returns>Why nobody can be called now, or null.</returns>
        public static string Problem(CommanderTable table)
        {
            double calledAt = table.Record.CalledToArmsAt;
            if (!table.Record.HasCallToArms)
            {
                return $"Needs the upgrade {Title}";
            }

            if (!WarningBell.IsIn(table))
            {
                return $"Needs a {WarningBell.Title} in the town";
            }

            if (IsActive(table))
            {
                return $"Everybody fights for {ArmsRules.Describe(ArmsRules.SecondsLeft(calledAt, Now))} more";
            }

            double wait = ArmsRules.SecondsUntilReady(calledAt, Now);
            if (wait > 0d)
            {
                return $"Ready again in {ArmsRules.Describe(wait)}";
            }

            return RaidNews.IsUnderAttack(table) || HasEnemies(table) ? null : "Only possible with enemies in the town";
        }

        public static void Start(Player player, CommanderTable table)
        {
            string problem = Problem(table);
            if (problem == null)
            {
                table.Record.CalledToArmsAt = Now;
                table.Save();
                SettlersPlugin.Log.LogInfo($"{table.Record.Title} was called to arms.");
            }

            player.Message(MessageHud.MessageType.Center, problem ?? "To arms! Everybody with a weapon joins the fight");
        }

        /// <summary>Also without a raid. The same ones that the guards go for.</summary>
        private static bool HasEnemies(CommanderTable table)
        {
            Player player = Player.m_localPlayer;
            return player != null && Character.GetAllCharacters().Exists(character => IsEnemy(player, character) && table.Record.Area.Contains(character.transform.position, GuardJob.ChaseMargin));
        }

        private static bool IsEnemy(Player player, Character character)
        {
            Character.Faction faction = character.GetFaction();
            return !character.IsDead()
                && !character.IsPlayer()
                && !character.IsTamed()
                && faction != Character.Faction.AnimalsVeg
                && faction != Character.Faction.TrainingDummy
                && BaseAI.IsEnemy(player, character);
        }

        /// <summary>Works on every computer, also those that do not move the settler.</summary>
        private static bool IsCalled(SettlerBody body) => IsActive(Cities.FindTown(body.TableId));
    }
}

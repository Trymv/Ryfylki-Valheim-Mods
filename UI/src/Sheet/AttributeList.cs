using System;
using System.Collections.Generic;
using UnityEngine;
using Modifier = HitData.DamageModifier;

namespace RyfylkiUI.Sheet
{
    /// <summary>
    /// All attributes that the window can show, in groups. Many are not in the game. A mod that adds one offers a Func(string) in
    /// ModLinks under "attribute." and the key written here, and then its line shows up by itself.
    /// </summary>
    internal static class AttributeList
    {
        private const string GoodColor = "#9BE07A";
        private const string BadColor = "#FF7A66";

        public static IReadOnlyList<IReadOnlyList<AttributeRow>> Groups { get; } = new[]
        {
            new[] { new AttributeRow("Level", "Level") },
            new[]
            {
                new AttributeRow("Vitality", "Vitality"),
                new AttributeRow("Endurance", "Endurance"),
                new AttributeRow("Mind", "Mind"),
                new AttributeRow("Strength", "Strength"),
                new AttributeRow("Dexterity", "Dexterity"),
                new AttributeRow("Intelligence", "Intelligence")
            },
            new[]
            {
                new AttributeRow("Health", "Health", player => Share(player.GetHealth(), player.GetMaxHealth())),
                new AttributeRow("Stamina", "Stamina", player => Share(player.GetStamina(), player.GetMaxStamina())),
                new AttributeRow("Eitr", "Eitr", player => Share(player.GetEitr(), player.GetMaxEitr())),
                new AttributeRow("Armour", "Armour", player => Mathf.RoundToInt(player.GetBodyArmor()).ToString())
            },
            new[]
            {
                new AttributeRow("Physical reduction", "PhysicalReduction", null, true),
                new AttributeRow("Blunt", "BluntResistance", player => Resistance(player, modifiers => modifiers.m_blunt)),
                new AttributeRow("Pierce", "PierceResistance", player => Resistance(player, modifiers => modifiers.m_pierce)),
                new AttributeRow("Slash", "SlashResistance", player => Resistance(player, modifiers => modifiers.m_slash))
            },
            new[]
            {
                new AttributeRow("Magic resistance", "MagicResistance", null, true),
                new AttributeRow("Fire", "FireResistance", player => Resistance(player, modifiers => modifiers.m_fire)),
                new AttributeRow("Cold", "ColdResistance", player => Resistance(player, modifiers => modifiers.m_frost)),
                new AttributeRow("Lightning", "LightningResistance", player => Resistance(player, modifiers => modifiers.m_lightning)),
                new AttributeRow("Radiant", "RadiantResistance"),
                new AttributeRow("Shadow", "ShadowResistance"),
                new AttributeRow("Necrotic", "NecroticResistance"),
                new AttributeRow("Spirit", "SpiritResistance", player => Resistance(player, modifiers => modifiers.m_spirit))
            },
            new[]
            {
                new AttributeRow("Other resistance", "OtherResistance", null, true),
                new AttributeRow("Toxic", "ToxicResistance", player => Resistance(player, modifiers => modifiers.m_poison)),
                new AttributeRow("Curse", "CurseResistance")
            }
        };

        private static string Share(float current, float most) => $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(most)}";

        private static string Resistance(Player player, Func<HitData.DamageModifiers, Modifier> choose)
        {
            int percent = PercentLess(choose(player.GetDamageModifiers()));
            string color = percent > 0 ? GoodColor : BadColor;
            return percent == 0 ? "0%" : $"<color={color}>{percent}%</color>";
        }

        /// <summary>How much of the damage is taken away. The numbers are the ones in HitData.ApplyModifier of the game.</summary>
        private static int PercentLess(Modifier modifier)
        {
            switch (modifier)
            {
                case Modifier.SlightlyResistant:
                    return 25;
                case Modifier.Resistant:
                    return 50;
                case Modifier.VeryResistant:
                    return 75;
                case Modifier.Immune:
                case Modifier.Ignore:
                    return 100;
                case Modifier.SlightlyWeak:
                    return -25;
                case Modifier.Weak:
                    return -50;
                case Modifier.VeryWeak:
                    return -100;
                default:
                    return 0;
            }
        }
    }
}

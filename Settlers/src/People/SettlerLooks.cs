using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    internal static class SettlerLooks
    {
        private const float BeardChance = 0.75f;
        private const int HairStyles = 20;
        private const int BeardStyles = 15;

        private static readonly string[] s_womenNames =
        {
            "Astrid", "Gudrun", "Ragnhild", "Sigrid", "Ingrid", "Solveig", "Torhild", "Gunnhild", "Hild", "Bergljot", "Liv", "Tora", "Yrsa", "Signe", "Ragna",
        };

        private static readonly string[] s_menNames =
        {
            "Arne", "Bjørn", "Eirik", "Halvard", "Leif", "Olav", "Sigurd", "Torstein", "Trygve", "Ulf", "Gaute", "Håkon", "Ivar", "Ketil", "Sverre",
        };

        private static readonly Color[] s_hairColors =
        {
            new Color(0.95f, 0.8f, 0.5f), new Color(0.75f, 0.5f, 0.25f), new Color(0.6f, 0.25f, 0.1f), new Color(0.3f, 0.2f, 0.12f), new Color(0.7f, 0.7f, 0.7f),
        };

        public static SettlerRecord MakeNew(ICollection<string> usedNames)
        {
            bool isFemale = Random.value < 0.5f;
            float skin = Random.Range(0.55f, 1f);
            Color hair = s_hairColors[Random.Range(0, s_hairColors.Length)];
            return new SettlerRecord
            {
                Id = ObjectId.MakeNew(),
                Name = ChooseName(isFemale ? s_womenNames : s_menNames, usedNames),
                IsFemale = isFemale,
                Hair = $"Hair{Random.Range(1, HairStyles + 1)}",
                Beard = !isFemale && Random.value < BeardChance ? $"Beard{Random.Range(1, BeardStyles + 1)}" : string.Empty,
                SkinColor = new Vector3(skin, skin, skin),
                HairColor = new Vector3(hair.r, hair.g, hair.b),
            };
        }

        private static string ChooseName(string[] names, ICollection<string> usedNames)
        {
            string[] free = names.Where(name => !usedNames.Contains(name)).ToArray();
            string[] choices = free.Length > 0 ? free : names;
            return choices[Random.Range(0, choices.Length)];
        }
    }
}

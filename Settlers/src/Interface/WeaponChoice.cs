using System.Collections.Generic;
using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.Interface
{
    /// <summary>What guards and thralls fight with, for the lists in the window.</summary>
    internal static class WeaponChoice
    {
        public static readonly IReadOnlyList<string> Names = new[] { "Close combat", "Bow or crossbow" };

        public static string NameFor(SettlerRecord settler) => Names[settler.IsArcher ? 1 : 0];

        public static void Choose(SettlerRecord settler, int choice) => settler.IsArcher = choice == 1;
    }
}

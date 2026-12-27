using System.Collections.Generic;
using System.Linq;

namespace RyfylkiQualityOfLife.Stations
{
    internal static class SmelterKind
    {
        private const string Coal = "Coal";
        private const string NormalWood = "Wood";
        private const string FineWood = "FineWood";

        public static bool IsKiln(Smelter smelter) => smelter.m_maxFuel == 0 && smelter.m_conversion.Exists(conversion => conversion.m_to != null && conversion.m_to.name == Coal);

        /// <summary>The game also uses this class for windmills, spinning wheels and hot tubs.</summary>
        public static bool IsSmelterOrKiln(Smelter smelter) => smelter.m_maxOre > 0 && (IsKiln(smelter) || (smelter.m_maxFuel > 0 && smelter.m_fuelItem != null));

        /// <summary>What to use first. Kilns get normal wood before other logs, and never fine wood.</summary>
        public static List<ItemDrop> UsableOres(Smelter smelter)
        {
            IEnumerable<ItemDrop> ores = smelter.m_conversion.Select(conversion => conversion.m_from).Where(ore => ore != null);
            return IsKiln(smelter) ? ores.Where(ore => ore.name != FineWood).OrderByDescending(ore => ore.name == NormalWood).ToList() : ores.ToList();
        }

        public static ItemDrop NormalWoodOf(Smelter kiln) => UsableOres(kiln).Find(ore => ore.name == NormalWood);

        public static ItemDrop CoalOf(Smelter kiln) => kiln.m_conversion.Select(conversion => conversion.m_to).FirstOrDefault(product => product != null && product.name == Coal);

        public static string NameOf(ItemDrop item) => item.m_itemData.m_shared.m_name;
    }
}

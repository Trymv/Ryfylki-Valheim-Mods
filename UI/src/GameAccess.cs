using System;
using System.Collections.Generic;
using HarmonyLib;

namespace RyfylkiUI
{
    /// <summary>The private parts of the game that this mod uses, in one place so an update of the game is easy to check.</summary>
    internal static class GameAccess
    {
        public static readonly Func<Player, bool> CanTakeInput = Method<Func<Player, bool>>(typeof(Player), "TakeInput");
        public static readonly Action<Humanoid> SetupEquipment = Method<Action<Humanoid>>(typeof(Humanoid), "SetupEquipment");
        public static readonly AccessTools.FieldRef<InventoryGui, ItemDrop.ItemData> DraggedItem = Field<InventoryGui, ItemDrop.ItemData>("m_dragItem");
        public static readonly AccessTools.FieldRef<InventoryGrid, List<InventoryElement>> ElementsOf = Field<InventoryGrid, List<InventoryElement>>("m_elements");
        public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> UtilityItem = Field<Humanoid, ItemDrop.ItemData>("m_utilityItem");
        public static readonly AccessTools.FieldRef<Character, bool> IsBlockKeyUsed = Field<Character, bool>("m_blocking");

        private static readonly Action<Inventory, bool, bool> s_changed = Method<Action<Inventory, bool, bool>>(typeof(Inventory), "Changed");

        /// <summary>Tells the game that items were moved, so weight, saving and the window follow.</summary>
        public static void NotifyChanged(Inventory inventory) => s_changed(inventory, true, false);

        private static T Method<T>(Type type, string name)
            where T : Delegate => AccessTools.MethodDelegate<T>(AccessTools.Method(type, name));

        private static AccessTools.FieldRef<TOwner, TField> Field<TOwner, TField>(string name) => AccessTools.FieldRefAccess<TOwner, TField>(name);
    }
}

using System;
using System.Collections.Generic;

namespace Ryfylki.Shared
{
    /// <summary>
    /// Lets one Ryfylki mod use a feature of another without needing it. A mod offers a method under a name, and the other looks
    /// it up each time. This file is compiled into each mod, so only types that all of them share may be used in the methods.
    /// </summary>
    internal static class ModLinks
    {
        // Offered by Ryfylki - UI.

        /// <summary>Func(Inventory, int): the rows without the hidden ones that hold the equipment slots.</summary>
        public const string NormalRows = "ui.normalRows";

        /// <summary>Func(ItemData, bool): the item is in one of the equipment, potion or arrow slots.</summary>
        public const string IsInSlot = "ui.isInSlot";

        /// <summary>Func(bool): the game drops what no longer has a place. Nothing may stop that.</summary>
        public const string IsDroppingLeftovers = "ui.isDroppingLeftovers";

        /// <summary>Func(ItemData, bool): the strength belt, while it has a slot of its own.</summary>
        public const string IsBeltWithOwnSlot = "ui.isBeltWithOwnSlot";

        /// <summary>Func(bool): the strength belt has a slot of its own.</summary>
        public const string HasBeltSlot = "ui.hasBeltSlot";

        /// <summary>Func(bool): the mouse wheel and the key for it are used to change arrows now.</summary>
        public const string IsChangingArrows = "ui.isChangingArrows";

        // Offered by Ryfylki - Quality of Life+.

        /// <summary>Func(string, bool): whether the feature behind one of the five names below is switched on.</summary>
        public const string IsFeatureOn = "quality.isFeatureOn";

        /// <summary>Action: sorts the inventory of the player.</summary>
        public const string Sort = "quality.sort";

        /// <summary>Action: puts items away in nearby chests.</summary>
        public const string Store = "quality.store";

        /// <summary>Action: fills up food, potions and arrows from nearby chests.</summary>
        public const string Restock = "quality.restock";

        /// <summary>Action: destroys the item that is held with the mouse, after a question.</summary>
        public const string Trash = "quality.trash";

        /// <summary>Action(string): looks for this text in nearby chests, and shows the result. An empty text ends the search.</summary>
        public const string SearchChests = "quality.searchChests";

        /// <summary>Func(bool): the key of the tool menu is held. Other mods cannot read it themselves while a menu hides it.</summary>
        public const string IsMenuKeyHeld = "quality.isMenuKeyHeld";

        // Offered by any mod that adds something for Ryfylki - UI to show.

        /// <summary>
        /// The start of the name of an attribute in the character window, such as "attribute.Vitality". Func(string): its value as text.
        /// The names are in the class AttributeList of Ryfylki - UI.
        /// </summary>
        public const string Attribute = "attribute.";

        /// <summary>Func(ItemData, bool): the item is a necklace.</summary>
        public const string IsNecklace = "slot.necklace";

        /// <summary>Func(ItemData, bool): the item is a ring.</summary>
        public const string IsRing = "slot.ring";

        private const string DataName = "Ryfylki.ModLinks";

        private static Dictionary<string, Delegate> Offered
        {
            get
            {
                Dictionary<string, Delegate> offered = AppDomain.CurrentDomain.GetData(DataName) as Dictionary<string, Delegate>;
                if (offered == null)
                {
                    offered = new Dictionary<string, Delegate>();
                    AppDomain.CurrentDomain.SetData(DataName, offered);
                }

                return offered;
            }
        }

        public static void Offer(string name, Delegate method) => Offered[name] = method;

        public static void Withdraw(params string[] names)
        {
            foreach (string name in names)
            {
                Offered.Remove(name);
            }
        }

        /// <summary>Null when the other mod is not installed, or has not started yet.</summary>
        public static T Find<T>(string name)
            where T : Delegate => Offered.TryGetValue(name, out Delegate method) ? method as T : null;
    }
}

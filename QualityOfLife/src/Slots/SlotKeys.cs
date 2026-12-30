using System.Linq;
using RyfylkiQualityOfLife.Chests;
using RyfylkiQualityOfLife.Common;

namespace RyfylkiQualityOfLife.Slots
{
    /// <summary>The keys for potions and arrows.</summary>
    internal static class SlotKeys
    {
        public static void Update(Player player)
        {
            if (!Keys.CanPlay(player))
            {
                return;
            }

            // Building Tools uses some of the arrow keys.
            bool isBuilding = player.InPlaceMode();
            foreach (ExtraSlot slot in ExtraSlots.All.Where(slot => slot.IsOn && slot.Key != null && !(isBuilding && slot.IsForArrows) && Keys.IsPressed(slot.Key)))
            {
                Use(player, ExtraSlots.ItemIn(slot));
            }
        }

        private static void Use(Player player, ItemDrop.ItemData item)
        {
            if (item == null)
            {
                player.Message(MessageHud.MessageType.Center, "This slot is empty");
            }
            else if (ItemKinds.IsArrow(item))
            {
                ChooseArrow(player, item);
            }
            else
            {
                player.UseItem(player.GetInventory(), item, true);
            }
        }

        private static void ChooseArrow(Player player, ItemDrop.ItemData arrow)
        {
            if (player.IsItemEquiped(arrow) || player.EquipItem(arrow))
            {
                player.Message(MessageHud.MessageType.TopLeft, arrow.m_shared.m_name, arrow.m_stack, arrow.GetIcon());
            }
        }
    }
}

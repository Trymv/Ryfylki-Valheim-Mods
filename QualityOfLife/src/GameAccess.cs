using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiQualityOfLife
{
    /// <summary>The private parts of the game that this mod uses, in one place so an update of the game is easy to check.</summary>
    internal static class GameAccess
    {
        public static readonly Func<Player, bool> CanTakeInput = Method<Func<Player, bool>>(typeof(Player), "TakeInput");
        public static readonly Func<Container, long, bool> HasChestAccess = Method<Func<Container, long, bool>>(typeof(Container), "CheckAccess");
        public static readonly Func<InventoryGui, bool> HasRepairableItems = Method<Func<InventoryGui, bool>>(typeof(InventoryGui), "HaveRepairableItems");
        public static readonly Action<InventoryGui> RepairOneItem = Method<Action<InventoryGui>>(typeof(InventoryGui), "RepairOneItem");
        public static readonly Func<Player, float> BuildStamina = Method<Func<Player, float>>(typeof(Player), "GetBuildStamina");
        public static readonly Action<Humanoid, bool, bool> ShowHandItems = Method<Action<Humanoid, bool, bool>>(typeof(Humanoid), "ShowHandItems");
        public static readonly Func<TombStone, bool> IsOwnGrave = Method<Func<TombStone, bool>>(typeof(TombStone), "IsOwner");
        public static readonly Action<MineRock5> LoadRockHealth = Method<Action<MineRock5>>(typeof(MineRock5), "LoadHealth");
        public static readonly Func<Plant, float> GrowTime = Method<Func<Plant, float>>(typeof(Plant), "GetGrowTime");
        public static readonly Func<Plant, double> PlantAge = Method<Func<Plant, double>>(typeof(Plant), "TimeSincePlanted");
        public static readonly Func<Fermenter, double> FermentingTime = Method<Func<Fermenter, double>>(typeof(Fermenter), "GetFermentationTime");
        public static readonly Func<Tameable, float> TamingTimeLeft = Method<Func<Tameable, float>>(typeof(Tameable), "GetRemainingTime");
        public static readonly Action<Smelter, string, bool> QueueOre = Method<Action<Smelter, string, bool>>(typeof(Smelter), "QueueOre");
        public static readonly Action<Smelter, float> SetFuel = Method<Action<Smelter, float>>(typeof(Smelter), "SetFuel");
        public static readonly Func<Smelter, float> GetFuel = Method<Func<Smelter, float>>(typeof(Smelter), "GetFuel");
        public static readonly Func<Smelter, int> GetQueueSize = Method<Func<Smelter, int>>(typeof(Smelter), "GetQueueSize");
        public static readonly Func<Smelter, float> GetBakeTimer = Method<Func<Smelter, float>>(typeof(Smelter), "GetBakeTimer");
        public static readonly Func<Smelter, Inventory, ItemDrop.ItemData> FindOre = Method<Func<Smelter, Inventory, ItemDrop.ItemData>>(typeof(Smelter), "FindCookableItem");
        public static readonly Action<InventoryGui, bool> UpdateCraftingPanel = Method<Action<InventoryGui, bool>>(typeof(InventoryGui), "UpdateCraftingPanel");
        public static readonly Action<Smelter> DropSmelterItems = Method<Action<Smelter>>(typeof(Smelter), "DropAllItems");
        public static readonly Action<Container> DropCargo = Method<Action<Container>>(typeof(Container), "OnDestroyed");
        public static readonly Action<Fireplace> ShowFireState = Method<Action<Fireplace>>(typeof(Fireplace), "UpdateState");
        public static readonly Func<Attack, Transform> AttackOrigin = Method<Func<Attack, Transform>>(typeof(Attack), "GetAttackOrigin");
        public static readonly Func<EnvMan, int> CurrentDay = Method<Func<EnvMan, int>>(typeof(EnvMan), "GetCurrentDay");

        public static readonly AccessTools.FieldRef<InventoryGui, ItemDrop.ItemData> DraggedItem = Field<InventoryGui, ItemDrop.ItemData>("m_dragItem");
        public static readonly AccessTools.FieldRef<InventoryGui, Inventory> DraggedFrom = Field<InventoryGui, Inventory>("m_dragInventory");
        public static readonly AccessTools.FieldRef<InventoryGui, int> DraggedAmount = Field<InventoryGui, int>("m_dragAmount");
        public static readonly AccessTools.FieldRef<InventoryGui, Container> OpenChest = Field<InventoryGui, Container>("m_currentContainer");
        public static readonly AccessTools.FieldRef<InventoryGui, ItemDrop.ItemData> SplitItem = Field<InventoryGui, ItemDrop.ItemData>("m_splitItem");
        public static readonly AccessTools.FieldRef<InventoryGui, Inventory> SplitFrom = Field<InventoryGui, Inventory>("m_splitInventory");
        public static readonly AccessTools.FieldRef<InventoryGui, bool> IsWaitingForStack = Field<InventoryGui, bool>("m_waitForContainerStack");
        public static readonly Action<InventoryGui> HideSplitDialog = Method<Action<InventoryGui>>(typeof(InventoryGui), "HideSplitDialog");
        public static readonly Action<InventoryGui> CloseChest = Method<Action<InventoryGui>>(typeof(InventoryGui), "CloseContainer");
        public static readonly Action<InventoryGui> TakeAllFromChest = Method<Action<InventoryGui>>(typeof(InventoryGui), "OnTakeAll");
        public static readonly Action<InventoryGui> StackAllInChest = Method<Action<InventoryGui>>(typeof(InventoryGui), "OnStackAll");
        public static readonly Action<InventoryGui> DropOutside = Method<Action<InventoryGui>>(typeof(InventoryGui), "OnDropOutside");
        public static readonly Action<InventoryGui, InventoryGrid, ItemDrop.ItemData, Vector2i, InventoryGrid.Modifier> SelectItem =
            Method<Action<InventoryGui, InventoryGrid, ItemDrop.ItemData, Vector2i, InventoryGrid.Modifier>>(typeof(InventoryGui), "OnSelectedItem");
        public static readonly AccessTools.FieldRef<Container, bool> IsChestInUse = Field<Container, bool>("m_inUse");
        public static readonly Func<Container, bool> LoadChest = Method<Func<Container, bool>>(typeof(Container), "Load");
        public static readonly Action<Container> ShowChestUse = Method<Action<Container>>(typeof(Container), "UpdateUseVisual");
        public static readonly AccessTools.FieldRef<InventoryGrid, List<InventoryElement>> ElementsOf = Field<InventoryGrid, List<InventoryElement>>("m_elements");
        public static readonly AccessTools.FieldRef<Container, ZNetView> ViewOf = Field<Container, ZNetView>("m_nview");
        public static readonly Action<ArmorStand> UpdateStandSupports = Method<Action<ArmorStand>>(typeof(ArmorStand), "UpdateSupports");
        public static readonly AccessTools.FieldRef<ArmorStand, ZNetView> ViewOfStand = Field<ArmorStand, ZNetView>("m_nview");
        public static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> ThingsByArea = Field<ZDOMan, List<ZDO>[]>("m_objectsBySector");
        public static readonly AccessTools.FieldRef<Player, GameObject> HeldPiece = Field<Player, GameObject>("m_placementGhost");
        public static readonly AccessTools.FieldRef<Player, PieceTable> HeldPieces = Field<Player, PieceTable>("m_buildPieces");
        public static readonly AccessTools.FieldRef<Character, Rigidbody> Body = Field<Character, Rigidbody>("m_body");
        public static readonly AccessTools.FieldRef<Character, CapsuleCollider> Capsule = Field<Character, CapsuleCollider>("m_collider");
        public static readonly AccessTools.FieldRef<Attack, Humanoid> Attacker = Field<Attack, Humanoid>("m_character");
        public static readonly Action<Humanoid> SetupEquipment = Method<Action<Humanoid>>(typeof(Humanoid), "SetupEquipment");
        public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> UtilityItem = Field<Humanoid, ItemDrop.ItemData>("m_utilityItem");
        public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> LeftItem = Field<Humanoid, ItemDrop.ItemData>("m_leftItem");
        public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> HiddenRightItem = Field<Humanoid, ItemDrop.ItemData>("m_hiddenRightItem");
        public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> HiddenLeftItem = Field<Humanoid, ItemDrop.ItemData>("m_hiddenLeftItem");
        public static readonly AccessTools.FieldRef<BaseAI, float> TimeSinceHurt = Field<BaseAI, float>("m_timeSinceHurt");
        public static readonly AccessTools.FieldRef<BaseAI, ZSyncAnimation> AnimatorOf = Field<BaseAI, ZSyncAnimation>("m_animator");

        public static readonly AccessTools.FieldRef<Character, Vector3> MoveDirection = Field<Character, Vector3>("m_moveDir");
        public static readonly AccessTools.FieldRef<Character, bool> IsBlockKeyUsed = Field<Character, bool>("m_blocking");
        public static readonly AccessTools.FieldRef<Character, bool> IsRunKeyUsed = Field<Character, bool>("m_run");
        public static readonly AccessTools.FieldRef<Character, Vector3> CurrentVelocity = Field<Character, Vector3>("m_currentVel");
        public static readonly AccessTools.FieldRef<Character, float> TimeSinceGround = Field<Character, float>("m_lastGroundTouch");
        public static readonly AccessTools.FieldRef<Character, float> TimeSinceJump = Field<Character, float>("m_jumpTimer");
        public static readonly AccessTools.FieldRef<Character, float> TimeSinceSwimming = Field<Character, float>("m_swimTimer");
        public static readonly AccessTools.FieldRef<Character, Rigidbody> GroundBody = Field<Character, Rigidbody>("m_lastGroundBody");
        public static readonly AccessTools.FieldRef<Character, Collider> GroundCollider = Field<Character, Collider>("m_lastGroundCollider");
        public static readonly AccessTools.FieldRef<Character, Vector3> GroundNormal = Field<Character, Vector3>("m_lastGroundNormal");
        public static readonly AccessTools.FieldRef<Character, float> HighestAltitude = Field<Character, float>("m_maxAirAltitude");
        public static readonly Func<Door, bool> CanUseDoor = Method<Func<Door, bool>>(typeof(Door), "CanInteract");
        public static readonly Func<Tameable, bool> HasSaddle = Method<Func<Tameable, bool>>(typeof(Tameable), "HaveSaddle");

        public static readonly AccessTools.FieldRef<Terminal.ConsoleCommand, Terminal.ConsoleEvent> CommandAction = Field<Terminal.ConsoleCommand, Terminal.ConsoleEvent>("action");
        public static readonly AccessTools.FieldRef<Terminal.ConsoleCommand, Terminal.ConsoleEventFailable> FailableCommandAction = Field<Terminal.ConsoleCommand, Terminal.ConsoleEventFailable>("actionFailable");
        public static readonly AccessTools.FieldRef<Dictionary<string, Terminal.ConsoleCommand>> Commands = AccessTools.StaticFieldRefAccess<Dictionary<string, Terminal.ConsoleCommand>>(AccessTools.Field(typeof(Terminal), "commands"));

        private static readonly FieldInfo s_selectedRecipe = AccessTools.Field(typeof(InventoryGui), "m_selectedRecipe");
        private static readonly PropertyInfo s_recipeOfPair = AccessTools.Property(AccessTools.Inner(typeof(InventoryGui), "RecipeDataPair"), "Recipe");
        private static readonly FieldInfo s_looseItems = AccessTools.Field(typeof(ItemDrop), "s_instances");
        private static readonly Action<Inventory, bool, bool> s_changed = Method<Action<Inventory, bool, bool>>(typeof(Inventory), "Changed");
        private static readonly FieldInfo s_rockParts = AccessTools.Field(typeof(MineRock5), "m_hitAreas");
        private static readonly FieldInfo s_partHealth = AccessTools.Field(AccessTools.Inner(typeof(MineRock5), "HitArea"), "m_health");
        private static readonly MethodInfo s_setupDrag = AccessTools.Method(typeof(InventoryGui), "SetupDragItem");
        private static readonly MethodInfo s_hoveredElement = AccessTools.Method(typeof(InventoryGrid), "GetHoveredElement");
        private static readonly MethodInfo s_mapPoint = AccessTools.Method(typeof(Minimap), "ScreenToWorldPoint");
        private static readonly MethodInfo s_pinRadius = AccessTools.PropertyGetter(typeof(Minimap), "PinInteractRadius");

        public static InventoryGrid PlayerGrid(InventoryGui window) => window.m_playerGrid;

        public static RectTransform TooltipAnchor(InventoryGrid grid) => grid.m_tooltipAnchor;

        /// <summary>Tells the game that items were moved, so weight, saving and the window follow.</summary>
        public static void NotifyChanged(Inventory inventory) => s_changed(inventory, true, false);

        public static void StopDragging(InventoryGui window) => s_setupDrag.Invoke(window, new object[] { null, null, 1 });

        public static ItemDrop.ItemData HoveredItem(InventoryGrid grid)
        {
            InventoryElement element = (InventoryElement)s_hoveredElement.Invoke(grid, null);
            return element == null || !element.gameObject.activeInHierarchy ? null : grid.GetInventory().GetItemAt(element.Position.x, element.Position.y);
        }

        /// <summary>The health of each part of a rock. Empty while the rock is being made.</summary>
        public static List<float> RockParts(MineRock5 rock)
        {
            List<float> healths = new List<float>();
            if (s_rockParts.GetValue(rock) is IEnumerable parts)
            {
                foreach (object part in parts)
                {
                    healths.Add((float)s_partHealth.GetValue(part));
                }
            }

            return healths;
        }

        /// <summary>Everything that lies on the ground.</summary>
        public static IEnumerable<ItemDrop> LooseItems() => (List<ItemDrop>)s_looseItems.GetValue(null);

        public static Vector3 MapPoint(Vector3 screenPosition) => (Vector3)s_mapPoint.Invoke(Minimap.instance, new object[] { screenPosition });

        public static float PinRadius => (float)s_pinRadius.Invoke(Minimap.instance, null);

        /// <summary>The network object is missing for a held piece, and for a moment when something is destroyed.</summary>
        public static ZDO SavedData(Component component)
        {
            ZNetView view = component.GetComponentInParent<ZNetView>();
            return view != null && view.IsValid() ? view.GetZDO() : null;
        }

        public static Recipe SelectedRecipe(InventoryGui window) => (Recipe)s_recipeOfPair.GetValue(s_selectedRecipe.GetValue(window));

        /// <summary>True when this PC decides about the object. Always true for everything nearby in single player.</summary>
        public static bool IsOwner(Component component)
        {
            ZNetView view = component.GetComponentInParent<ZNetView>();
            return view != null && view.IsValid() && view.IsOwner();
        }

        private static T Method<T>(Type type, string name)
            where T : Delegate => AccessTools.MethodDelegate<T>(AccessTools.Method(type, name));

        private static AccessTools.FieldRef<TOwner, TField> Field<TOwner, TField>(string name) => AccessTools.FieldRefAccess<TOwner, TField>(name);
    }
}

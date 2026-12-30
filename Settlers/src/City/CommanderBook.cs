using System.Globalization;
using System.Linq;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>An item that opens the window of the commander table it came from.</summary>
    internal static class CommanderBook
    {
        public const string Title = "Jarl's Book";

        /// <summary>Never change these two: they are saved with the item.</summary>
        private const string Name = "ryfylki_commanderbook";
        private const string TableKey = "ryfylki.settlers.table";

        private static readonly Vector3 s_size = new Vector3(0.24f, 0.07f, 0.32f);
        private static readonly Color s_cover = new Color(0.35f, 0.16f, 0.07f);

        public static void Add()
        {
            CustomItem item = new CustomItem(Name, "LeatherScraps");
            ItemDrop.ItemData.SharedData shared = item.ItemDrop.m_itemData.m_shared;
            shared.m_name = Title;
            shared.m_description = "Use it to manage your town without standing at the table. It works as long as the town is close enough to be loaded.";
            shared.m_itemType = ItemDrop.ItemData.ItemType.Misc;
            shared.m_maxStackSize = 1;
            shared.m_weight = 0.5f;
            shared.m_teleportable = true;
            shared.m_icons = new[] { DrawIcon() };
            MakeModel(item.ItemPrefab);
            bool isAdded = ItemManager.Instance.AddItem(item);
            SettlersPlugin.Log.LogInfo($"{Title}: {(isAdded ? "added" : "could not be added")}.");
        }

        /// <returns>Null when the game did not take the book.</returns>
        public static ItemDrop.ItemData Make(long tableId)
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(Name);
            if (prefab == null)
            {
                return null;
            }

            ItemDrop.ItemData item = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
            item.m_dropPrefab = prefab;
            item.m_stack = 1;
            item.m_customData[TableKey] = tableId.ToString(CultureInfo.InvariantCulture);
            return item;
        }

        public static bool IsBook(ItemDrop.ItemData item) => item?.m_dropPrefab != null && item.m_dropPrefab.name == Name;

        public static void Open(Player player, ItemDrop.ItemData book)
        {
            book.m_customData.TryGetValue(TableKey, out string saved);
            long.TryParse(saved, NumberStyles.Integer, CultureInfo.InvariantCulture, out long tableId);
            CommanderTable table = tableId == 0L ? null : Cities.Find(tableId);
            if (table == null)
            {
                player.Message(MessageHud.MessageType.Center, "The town is too far away");
            }
            else if (PrivateArea.CheckAccess(table.transform.position))
            {
                InventoryGui.instance.Hide();
                CityWindow.OpenFromBook(table);
            }
        }

        /// <summary>The game has no book, so this is a flat box in place of the leather.</summary>
        private static void MakeModel(GameObject prefab)
        {
            MeshRenderer[] old = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Material material = old.Length > 0 ? new Material(old[0].sharedMaterial) : new Material(Shader.Find("Standard"));
            material.color = s_cover;
            material.mainTexture = null;
            old.ToList().ForEach(part => part.enabled = false);
            GameObject book = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(book.GetComponent<Collider>());
            book.name = "book";
            book.layer = prefab.layer;
            book.transform.SetParent(prefab.transform, false);
            book.transform.localPosition = Vector3.up * s_size.y * 0.5f;
            book.transform.localScale = s_size;
            book.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Sprite DrawIcon()
        {
            const int size = 128;
            Texture2D picture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int i = 0; i < size * size; i++)
            {
                picture.SetPixel(i % size, i / size, BookPicture.PixelAt(i % size, i / size, size));
            }

            picture.Apply();
            return Sprite.Create(picture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }
    }

    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UseItem))]
    internal static class UseBookPatch
    {
        private static bool Prefix(Humanoid __instance, ItemDrop.ItemData item)
        {
            if (!CommanderBook.IsBook(item) || __instance != Player.m_localPlayer)
            {
                return true;
            }

            CommanderBook.Open(Player.m_localPlayer, item);
            return false;
        }
    }
}

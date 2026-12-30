using System.Collections.Generic;
using System.Linq;
using RyfylkiUI.Common;
using RyfylkiUI.Slots;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Display
{
    /// <summary>
    /// Diamonds in the lower left corner: a large one with a painting of the game until there are abilities to show, the boss
    /// power beside it, and three rows with potions, arrows and food.
    /// </summary>
    internal static class CornerDisplay
    {
        private const float LargeHalf = 108f;
        private const float BossHalf = 38f;
        private const float SmallHalf = 27f;
        private const float SmallTextSize = 14f;
        private const float BossTextSize = 15f;
        private const float Gap = 4f;
        private const float Step = (2f * SmallHalf) + Gap;
        private const int CellsPerRow = 3;
        private const float FoodSecondsShownAsMinutes = 60f;
        private static readonly Vector2 s_cornerDistance = new Vector2(14f, 14f);

        // The boss power, the painting and the food stand on the same line, with the same gap between all diamonds.
        private static readonly Vector2 s_bossMiddle = new Vector2(BossHalf, BossHalf);
        private static readonly Vector2 s_largeMiddle = PlaceRightOf(s_bossMiddle, BossHalf, LargeHalf, LargeHalf);
        private static readonly Vector2 s_firstFood = PlaceRightOf(s_largeMiddle, LargeHalf, SmallHalf, SmallHalf + Step) - new Vector2(0f, Step);
        private static readonly Vector2 s_firstArrow = PlaceRightOf(s_largeMiddle, LargeHalf, SmallHalf, SmallHalf + (Step * 0.5f));
        private static readonly Vector2 s_firstPotion = PlaceRightOf(s_largeMiddle, LargeHalf, SmallHalf, SmallHalf + Step);
        private static readonly Color s_waitingPower = new Color(0.55f, 0.5f, 0.5f, 0.75f);

        /// <summary>Makes the grey painting look like old bronze.</summary>
        private static readonly Color s_paintingColor = new Color(1f, 0.84f, 0.62f);

        private static RectTransform s_area;
        private static DiamondCell s_boss;
        private static List<DiamondCell> s_potions;
        private static List<DiamondCell> s_arrows;
        private static List<DiamondCell> s_foods;

        public static void Make(RectTransform screen, Hud hud)
        {
            s_area = UiParts.MakeArea(screen, "RyfylkiCorner");
            s_area.anchorMin = Vector2.zero;
            s_area.anchorMax = Vector2.zero;
            s_area.pivot = Vector2.zero;
            s_area.anchoredPosition = s_cornerDistance;
            s_area.sizeDelta = Vector2.zero;
            MakePainting(hud);
            s_boss = new DiamondCell(s_area, "RyfylkiBossPower", s_bossMiddle, BossHalf, BossTextSize);
            s_potions = MakeRow("RyfylkiPotion", s_firstPotion);
            s_foods = MakeRow("RyfylkiFood", s_firstFood);
            s_arrows = MakeRow("RyfylkiArrow", s_firstArrow);
        }

        public static void Update(Hud hud, Player player)
        {
            float size = UiPlugin.Options.CornerSize.Value;
            s_area.localScale = new Vector3(size, size, 1f);
            ShowBossPower(hud, player);
            ShowPotions();
            ShowArrows(player);
            ShowFoods(player);
        }

        /// <summary>Slanted sides are the same distance apart when the steps sideways and upwards together are the same.</summary>
        private static Vector2 PlaceRightOf(Vector2 neighbour, float neighbourHalf, float ownHalf, float height)
        {
            return new Vector2(neighbour.x + neighbourHalf + ownHalf + Gap - Mathf.Abs(height - neighbour.y), height);
        }

        private static void MakePainting(Hud hud)
        {
            RectTransform place = UiParts.MakeArea(s_area, "RyfylkiAbilities");
            UiParts.PlaceMiddle(place, s_largeMiddle, Vector2.one * (LargeHalf * 2f));
            Image shape = UiParts.MakeImage(place, "Shape", Drawings.LargeDiamond, UiParts.Dark);
            UiParts.Fill(shape.rectTransform, 2f);
            shape.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Image painting = UiParts.MakeImage(shape.transform, "Painting", hud.m_loadingImage.sprite, s_paintingColor);
            painting.enabled = painting.sprite != null;
            if (painting.enabled)
            {
                Vector2 pictureSize = painting.sprite.rect.size;
                RectTransform area = painting.rectTransform;
                area.sizeDelta = new Vector2(LargeHalf * 2f * pictureSize.x / pictureSize.y, LargeHalf * 2f);
            }

            UiParts.Fill(UiParts.MakeImage(place, "Edge", Drawings.LargeDiamondEdge, Color.white).rectTransform);
        }

        private static List<DiamondCell> MakeRow(string name, Vector2 first)
        {
            return Enumerable.Range(0, CellsPerRow).Select(i => new DiamondCell(s_area, name, first + new Vector2(i * Step, 0f), SmallHalf, SmallTextSize)).ToList();
        }

        /// <summary>The texts come from the game's own icon, because other mods change them there.</summary>
        private static void ShowBossPower(Hud hud, Player player)
        {
            if (!hud.m_gpRoot.gameObject.activeSelf)
            {
                s_boss.ShowEmpty(string.Empty);
                s_boss.SetShade(0f);
                return;
            }

            player.GetGuardianPowerHUD(out StatusEffect power, out float secondsLeft);
            bool isWaiting = power != null && secondsLeft > 0f;
            s_boss.Show(hud.m_gpIcon.sprite, string.Empty, hud.m_gpCooldown.text);
            s_boss.SetIconColor(isWaiting ? s_waitingPower : Color.white);
            s_boss.SetShade(isWaiting && power.m_cooldown > 0f ? Mathf.Clamp01(secondsLeft / power.m_cooldown) : 0f);
        }

        private static void ShowPotions()
        {
            List<ExtraSlot> slots = SlotsOf(false);
            for (int i = 0; i < s_potions.Count; i++)
            {
                s_potions[i].Area.gameObject.SetActive(i < slots.Count);
                if (i < slots.Count)
                {
                    ShowItem(s_potions[i], ExtraSlots.ItemIn(slots[i]), KeyOf(slots[i]));
                }
            }
        }

        /// <summary>Arrows that are in use without having a slot stand in the first free place.</summary>
        private static void ShowArrows(Player player)
        {
            string ammoType = ArrowChoice.AmmoTypeInHand(player);
            ItemDrop.ItemData current = ammoType == null ? null : ArrowChoice.FindCurrent(player, ammoType);
            List<ExtraSlot> slots = SlotsOf(true);
            List<ItemDrop.ItemData> arrows = slots.Select(ExtraSlots.ItemIn).ToList();
            List<string> keys = slots.Select(KeyOf).ToList();
            int free = arrows.IndexOf(null);
            if (current != null && !arrows.Contains(current) && (free >= 0 || slots.Count == 0))
            {
                arrows = arrows.Count == 0 ? new List<ItemDrop.ItemData> { null } : arrows;
                keys = keys.Count == 0 ? new List<string> { string.Empty } : keys;
                arrows[Mathf.Max(0, free)] = current;
                keys[Mathf.Max(0, free)] = string.Empty;
            }

            for (int i = 0; i < s_arrows.Count; i++)
            {
                s_arrows[i].Area.gameObject.SetActive(i < arrows.Count);
                if (i < arrows.Count)
                {
                    ShowItem(s_arrows[i], arrows[i], keys[i]);
                    s_arrows[i].SetMarked(current != null && arrows[i] == current);
                }
            }
        }

        private static void ShowFoods(Player player)
        {
            List<Player.Food> foods = player.GetFoods();
            for (int i = 0; i < s_foods.Count; i++)
            {
                if (i < foods.Count)
                {
                    ShowFood(s_foods[i], foods[i]);
                }
                else
                {
                    s_foods[i].ShowEmpty(string.Empty);
                }
            }
        }

        /// <summary>Blinks when there is room for more of it, as in the game.</summary>
        private static void ShowFood(DiamondCell cell, Player.Food food)
        {
            float seconds = food.m_time / global::Game.m_foodRate;
            string time = seconds >= FoodSecondsShownAsMinutes ? $"{Mathf.CeilToInt(seconds / FoodSecondsShownAsMinutes)}m" : $"{Mathf.FloorToInt(seconds)}s";
            cell.Show(food.m_item.GetIcon(), string.Empty, time);
            cell.SetIconColor(new Color(1f, 1f, 1f, food.CanEatAgain() ? 0.7f + (Mathf.Sin(Time.time * 5f) * 0.3f) : 1f));
        }

        private static void ShowItem(DiamondCell cell, ItemDrop.ItemData item, string key)
        {
            if (item == null)
            {
                cell.ShowEmpty(key);
            }
            else
            {
                cell.Show(item.GetIcon(), key, item.m_stack.ToString());
            }
        }

        /// <summary>None while the slots cannot be used, such as with an old version of Quality of Life+.</summary>
        private static List<ExtraSlot> SlotsOf(bool isForArrows)
        {
            return ExtraSlots.All.Where(slot => slot.Key != null && slot.IsForArrows == isForArrows && slot.IsOn && !OldQualityOfLife.IsInstalled).ToList();
        }

        private static string KeyOf(ExtraSlot slot) => slot.Key.Value == KeyCode.None ? string.Empty : slot.Key.Value.ToString();
    }
}

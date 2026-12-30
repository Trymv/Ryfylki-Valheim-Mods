using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RyfylkiUI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RyfylkiUI.Display
{
    /// <summary>
    /// The game's own bar with keys 1 to 8, moved to the bottom of the screen. It only has places up to the last one that is
    /// used, so empty places are added. Can fade away some seconds after it was used.
    /// </summary>
    internal static class QuickBar
    {
        private const int PlaceCount = 8;
        private const float CellSize = 64f;
        private const float DistanceFromBottom = 78f;
        private const float DistanceOfOtherParts = 10f;
        private const float FadeSpeed = 3f;
        private const float NormalHeightOfBars = 130f;

        private static readonly List<GameObject> s_emptyPlaces = new List<GameObject>();
        private static readonly List<MovedPart> s_partsAbove = new List<MovedPart>();
        private static HotkeyBar s_bar;
        private static MovedPart s_place;
        private static CanvasGroup s_look;
        private static float s_lastUse;

        private static bool IsMoved => UiPlugin.Options.QuickBar.Value;

        private static float Size => UiPlugin.Options.QuickBarSize.Value;

        private static float TopOfBar => DistanceFromBottom + (CellSize * Size);

        public static void Make(Hud hud)
        {
            s_emptyPlaces.Clear();
            s_partsAbove.Clear();
            s_lastUse = Time.time;
            s_bar = hud.m_rootObject.GetComponentInChildren<HotkeyBar>(true);
            if (s_bar == null)
            {
                UiPlugin.Log.LogWarning("The bar with keys 1 to 8 was not found, so it stays where it is.");
                return;
            }

            s_place = new MovedPart((RectTransform)s_bar.transform);
            s_look = s_bar.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < PlaceCount; i++)
            {
                s_emptyPlaces.Add(MakeEmptyPlace(i));
            }

            foreach (Transform part in new[] { hud.m_buildHud.transform.Find("SelectedInfo"), hud.m_mountPanel.transform }.Where(part => part != null))
            {
                s_partsAbove.Add(new MovedPart((RectTransform)part));
            }
        }

        public static void Update(Hud hud)
        {
            if (s_bar == null)
            {
                return;
            }

            ShowEmptyPlaces();
            if (IsMoved)
            {
                MoveDown();
                s_partsAbove.ForEach(part => part.MoveTo(part.NormalPlace + new Vector2(0f, Mathf.Max(0f, TopOfBar + DistanceOfOtherParts - part.NormalPlace.y))));
                RaiseSmallBar(hud.m_adrenalineBarRoot);
                RaiseSmallBar(hud.m_staminaBar2Root);
                RaiseSmallBar(hud.m_eitrBarRoot);
            }
            else
            {
                s_place.PutBack();
                s_partsAbove.ForEach(part => part.PutBack());
            }

            UpdateLook();
        }

        private static void MoveDown()
        {
            float width = ((PlaceCount - 1) * s_bar.m_elementSpace) + CellSize;
            RectTransform area = s_place.Area;
            area.anchorMin = new Vector2(0.5f, 0f);
            area.anchorMax = new Vector2(0.5f, 0f);
            area.localScale = new Vector3(Size, Size, 1f);
            s_place.MoveTo(new Vector2(-width * 0.5f * Size, TopOfBar));
        }

        /// <summary>The game writes the place of these in every frame, higher up while you build or sail.</summary>
        private static void RaiseSmallBar(RectTransform bar)
        {
            float height = TopOfBar + DistanceOfOtherParts;
            if (Mathf.Approximately(bar.anchoredPosition.y, NormalHeightOfBars) && height > NormalHeightOfBars)
            {
                bar.anchoredPosition = new Vector2(bar.anchoredPosition.x, height);
            }
        }

        private static GameObject MakeEmptyPlace(int index)
        {
            GameObject place = Object.Instantiate(s_bar.m_elementPrefab, s_bar.transform);
            place.name = "RyfylkiEmptyPlace";
            place.transform.localPosition = new Vector3(index * s_bar.m_elementSpace, 0f, 0f);
            Object.Destroy(place.GetComponent<Button>());
            foreach (Transform part in place.transform)
            {
                part.gameObject.SetActive(part.name == "bkg" || part.name == "binding");
            }

            place.transform.Find("binding").GetComponent<TMP_Text>().text = (index + 1).ToString();
            return place;
        }

        private static void ShowEmptyPlaces()
        {
            int usedCount = s_bar.transform.childCount - s_emptyPlaces.Count;
            bool isKeyShown = !ZInput.IsGamepadActive();
            for (int i = 0; i < s_emptyPlaces.Count; i++)
            {
                s_emptyPlaces[i].SetActive(IsMoved && i >= usedCount);
                s_emptyPlaces[i].transform.Find("binding").gameObject.SetActive(isKeyShown);
            }
        }

        private static void UpdateLook()
        {
            float seconds = UiPlugin.Options.QuickBarSeconds.Value;
            bool isShown = !IsMoved || seconds <= 0f || InventoryGui.IsVisible() || Time.time - s_lastUse < seconds;
            s_look.alpha = isShown ? 1f : Mathf.MoveTowards(s_look.alpha, UiPlugin.Options.QuickBarHiddenOpacity.Value, FadeSpeed * Time.deltaTime);
        }

        [HarmonyPatch(typeof(Player), nameof(Player.UseHotbarItem))]
        internal static class UsePatch
        {
            private static void Postfix(Player __instance)
            {
                if (__instance == Player.m_localPlayer)
                {
                    s_lastUse = Time.time;
                }
            }
        }
    }
}

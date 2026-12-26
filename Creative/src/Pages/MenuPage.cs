using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>One tab in the Creative menu.</summary>
    internal abstract class MenuPage
    {
        protected MenuPage(CreativePlugin plugin)
        {
            Plugin = plugin;
        }

        public abstract string Name { get; }

        /// <summary>The item list also works without cheats.</summary>
        public virtual bool NeedsCheats => true;

        public virtual bool IsVisible => true;

        protected CreativePlugin Plugin { get; }

        public abstract void Draw(Rect area);

        protected static bool Button(string text, string tooltip = "")
        {
            return GUILayout.Button(new GUIContent(text, tooltip), MenuStyle.Button, GUILayout.Height(MenuStyle.RowHeight));
        }

        protected static bool Choice(string text, bool isChosen, params GUILayoutOption[] size)
        {
            return GUILayout.Button(text, isChosen ? MenuStyle.ChosenButton : MenuStyle.Button, size);
        }
    }
}

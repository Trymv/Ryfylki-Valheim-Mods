using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Jobs;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Interface
{
    /// <summary>
    /// How much of each kind a settler plants, cooks or brings. The shares are never more than 100% together. Short lists show
    /// everything. Long ones only show what was added, except for brewers.
    /// </summary>
    internal sealed class SharesPanel
    {
        private const int LongestNumber = 3;
        private const int LongestFullList = 12;
        private const int Whole = 100;

        private readonly Dictionary<SettlerJob, IReadOnlyList<ShareKind>> _kinds = new Dictionary<SettlerJob, IReadOnlyList<ShareKind>>();
        private ZNetScene _scene;

        /// <summary>
        /// The shares from before the mouse button went down. Without them, dragging a slider to the end and back would lose
        /// what the others had.
        /// </summary>
        private Dictionary<string, int> _before = new Dictionary<string, int>();

        public void Draw(CommanderTable table, SettlerRecord settler, IShareSource source)
        {
            JobShares shares = settler.SharesOf(settler.Job);
            if (GUIUtility.hotControl == 0)
            {
                _before = shares.Amounts.ToDictionary(share => share.Key, share => share.Value);
            }

            List<ShareKind> kinds = KindsOf(settler.Job, source).Where(kind => source.IsOpen(table, kind.Name) || (shares.Amounts.TryGetValue(kind.Name, out int share) && share > 0)).ToList();
            if (kinds.Count == 0)
            {
                Controls.DrawText("Nothing yet. Research and new materials open more", WindowStyles.Orange);
            }

            // Brewers were thought to have no choice at all while the list only showed a button.
            bool isFullList = kinds.Count <= LongestFullList || settler.Job == SettlerJob.Brewer;
            List<ShareKind> shown = kinds.Where(kind => isFullList || shares.Amounts.ContainsKey(kind.Name)).ToList();
            shown.ForEach(kind => DrawKind(table, settler, source, kind, !isFullList));
            if (!isFullList)
            {
                DrawAdding(table, settler, kinds.Except(shown).ToList());
            }
        }

        public void DrawSum(SettlerRecord settler) => Controls.DrawText($"{settler.SharesOf(settler.Job).Amounts.Values.Sum()}% of 100% are used", WindowStyles.Beige);

        /// <summary>Other worlds can have other things, from other mods.</summary>
        private IReadOnlyList<ShareKind> KindsOf(SettlerJob job, IShareSource source)
        {
            if (_scene != ZNetScene.instance)
            {
                _scene = ZNetScene.instance;
                _kinds.Clear();
            }

            if (!_kinds.TryGetValue(job, out IReadOnlyList<ShareKind> kinds))
            {
                kinds = source.Kinds;
                _kinds[job] = kinds;
            }

            return kinds;
        }

        private void DrawKind(CommanderTable table, SettlerRecord settler, IShareSource source, ShareKind kind, bool canRemove)
        {
            JobShares shares = settler.SharesOf(settler.Job);
            shares.Amounts.TryGetValue(kind.Name, out int share);
            bool isLocked = shares.Locked.Contains(kind.Name);
            GUILayout.BeginHorizontal();
            DrawTitle(kind, share > 0 ? source.ProblemOf(table, settler, kind.Name) : null);
            if (source is IRecipeSource recipes)
            {
                Controls.DrawInfo(() => recipes.DescribeCost(kind.Name));
            }

            GUI.enabled = !isLocked;
            int wanted = Controls.DrawSlider(share, 380f);
            GUILayout.Space(12f);
            wanted = ReadNumber(wanted);
            GUI.enabled = true;
            Controls.DrawText("%", 30f, Color.white);
            GUILayout.FlexibleSpace();
            Controls.DrawTab(isLocked ? "Locked" : "Lock", 100f, isLocked, () => SwitchLock(table, settler, kind.Name));
            if (canRemove)
            {
                Controls.DrawDangerButton("Remove", 100f, () => Remove(table, settler, kind.Name));
            }

            GUILayout.EndHorizontal();
            if (wanted != share)
            {
                shares.Amounts = PercentShares.Change(_before, shares.Locked, kind.Name, wanted);
                table.Save();
            }
        }

        /// <summary>Red when the settler cannot make or find it now.</summary>
        private static void DrawTitle(ShareKind kind, string problem)
        {
            const float width = 230f;
            Rect icon = GUILayoutUtility.GetRect(Controls.LineHeight, Controls.LineHeight, WindowStyles.Text, GUILayout.Width(Controls.LineHeight), GUILayout.Height(Controls.LineHeight));
            if (kind.Icon != null)
            {
                GuiTools.DrawSpriteUnscaled(icon, kind.Icon, Color.white);
            }

            Controls.DrawText(kind.Title, width, problem == null ? Color.white : WindowStyles.Red);
            if (problem != null)
            {
                Controls.ExplainLast(problem);
            }
        }

        private static void DrawAdding(CommanderTable table, SettlerRecord settler, IReadOnlyList<ShareKind> others)
        {
            const float width = 320f;
            GUILayout.BeginHorizontal();
            DropDown.Draw("Add share", "Add...", others.Select(kind => kind.Title).ToList(), width, choice => Add(table, settler, others[choice].Name));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>The new kind gets as much as the others have on average.</summary>
        private static void Add(CommanderTable table, SettlerRecord settler, string kind)
        {
            SettlerJob job = settler.Job;
            CityActions.Change(table, settler.Id, changed =>
            {
                JobShares shares = changed.SharesOf(job);
                shares.Amounts = PercentShares.Change(shares.Amounts, shares.Locked, kind, Whole / (shares.Amounts.Count + 1));
            });
        }

        private static void Remove(CommanderTable table, SettlerRecord settler, string kind)
        {
            SettlerJob job = settler.Job;
            CityActions.Change(table, settler.Id, changed =>
            {
                JobShares shares = changed.SharesOf(job);
                shares.Locked.Remove(kind);
                shares.Amounts = PercentShares.Change(shares.Amounts, shares.Locked, kind, 0);
                shares.Amounts.Remove(kind);
            });
        }

        private static int ReadNumber(int shown)
        {
            string text = Controls.DrawField(shown.ToString(), LongestNumber, 62f);
            if (text.Length == 0)
            {
                return 0;
            }

            return int.TryParse(text, out int typed) ? Mathf.Clamp(typed, 0, Whole) : shown;
        }

        private static void SwitchLock(CommanderTable table, SettlerRecord settler, string kind)
        {
            SettlerJob job = settler.Job;
            CityActions.Change(table, settler.Id, changed =>
            {
                HashSet<string> locked = changed.SharesOf(job).Locked;
                if (!locked.Remove(kind))
                {
                    locked.Add(kind);
                }
            });
        }
    }
}

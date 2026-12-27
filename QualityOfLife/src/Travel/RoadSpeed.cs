using System.Linq;
using UnityEngine;

namespace RyfylkiQualityOfLife.Travel
{
    /// <summary>The buff "On the road", for ground that is paved or trampled to dirt.</summary>
    internal static class RoadSpeed
    {
        private const string EffectName = "RyfylkiOnTheRoad";
        private const string RoadTool = "Hoe";
        private const string StonePiece = "paved_road";
        private const string DirtPiece = "path";
        private const float SecondsBetweenChecks = 0.2f;
        private const float SecondsToKeep = 1.5f;
        private const float HeightAboveGround = 0.6f;
        private const float ClearlyPainted = 0.5f;

        private static readonly int s_effectHash = EffectName.GetStableHashCode();
        private static float s_nextCheck;
        private static float s_lastOnRoad;
        private static float s_speed;
        private static bool s_isStone;

        public static void Update(Player player)
        {
            if (Time.time < s_nextCheck)
            {
                return;
            }

            s_nextCheck = Time.time + SecondsBetweenChecks;
            bool isStone = false;
            float speed = QualityOfLifePlugin.Options.RoadSpeed.Value ? SpeedAt(player, out isStone) : 0f;
            if (speed > 0f)
            {
                s_lastOnRoad = Time.time;
                Show(player, speed, isStone);
            }
            else if (Time.time - s_lastOnRoad > SecondsToKeep)
            {
                player.GetSEMan().RemoveStatusEffect(s_effectHash, true);
            }
        }

        private static void Show(Player player, float speed, bool isStone)
        {
            SEMan effects = player.GetSEMan();
            bool isSame = effects.HaveStatusEffect(s_effectHash) && Mathf.Approximately(speed, s_speed) && isStone == s_isStone;
            if (isSame)
            {
                return;
            }

            effects.RemoveStatusEffect(s_effectHash, true);
            effects.AddStatusEffect(MakeEffect(speed, isStone));
            s_speed = speed;
            s_isStone = isStone;
        }

        private static float SpeedAt(Player player, out bool isStone)
        {
            isStone = false;
            Vector3 position = player.transform.position;
            bool isOnGround = player.IsOnGround() && !player.IsSwimming() && !player.InInterior() && Heightmap.GetHeight(position, out float height) && Mathf.Abs(position.y - height) < HeightAboveGround;
            Heightmap ground = isOnGround ? Heightmap.FindHeightmap(position) : null;
            if (ground == null)
            {
                return 0f;
            }

            // The paint is shifted half a metre from the height points.
            Color paint = ground.GetPaintMask(position - new Vector3(0.5f, 0f, 0.5f));
            bool isDeepSnow = paint.r > ClearlyPainted && paint.g > ClearlyPainted && paint.b > ClearlyPainted;
            if (isDeepSnow)
            {
                return 0f;
            }

            QualityOptions options = QualityOfLifePlugin.Options;
            isStone = paint.b > ClearlyPainted;
            if (isStone)
            {
                return options.StoneRoadSpeed.Value;
            }

            return paint.r > ClearlyPainted ? options.DirtRoadSpeed.Value : 0f;
        }

        private static StatusEffect MakeEffect(float speed, bool isStone)
        {
            SE_Stats effect = ScriptableObject.CreateInstance<SE_Stats>();
            effect.name = EffectName;
            effect.m_name = "On the road";
            effect.m_tooltip = isStone ? "Stone roads let you move faster." : "Dirt roads let you move a little faster.";
            effect.m_icon = FindIcon(isStone ? StonePiece : DirtPiece);
            effect.m_speedModifier = speed;
            return effect;
        }

        /// <summary>The picture of the road in the menu of the hoe.</summary>
        private static Sprite FindIcon(string roadPiece)
        {
            ItemDrop hoe = ObjectDB.instance.GetItemPrefab(RoadTool)?.GetComponent<ItemDrop>();
            if (hoe == null)
            {
                return null;
            }

            GameObject road = hoe.m_itemData.m_shared.m_buildPieces.m_pieces.FirstOrDefault(piece => piece != null && piece.name.StartsWith(roadPiece));
            return road == null ? hoe.m_itemData.GetIcon() : road.GetComponent<Piece>().m_icon;
        }
    }
}

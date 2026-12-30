using System.Collections.Generic;
using RyfylkiSettlers.Interface;
using RyfylkiSettlers.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RyfylkiSettlers.People
{
    /// <summary>The sign on a pole that a settler on strike holds up. It runs on the computers of all players.</summary>
    internal sealed class StrikeSign : MonoBehaviour
    {
        private const string BedPrefab = "bed";
        private const string FoodPrefab = "CookedMeat";
        private const int PictureSize = 192;

        /// <summary>In metres, seen from the hand.</summary>
        private static readonly Vector3 s_poleMiddle = new Vector3(0f, 0.3f, 0f);
        private static readonly Vector3 s_poleSize = new Vector3(0.05f, 1.7f, 0.05f);
        private static readonly Vector3 s_boardMiddle = new Vector3(0f, 1.1f, 0f);
        private static readonly Vector3 s_boardSize = new Vector3(0.66f, 0.66f, 0.06f);
        private const float PaperSize = 0.6f;

        private static readonly Dictionary<StrikeReason, Material> s_papers = new Dictionary<StrikeReason, Material>();

        private readonly List<MeshRenderer> _papers = new List<MeshRenderer>();
        private SettlerBody _body;
        private Transform _hand;
        private Transform _sign;
        private StrikeReason _shown;
        private bool _canShow;

        private void Awake()
        {
            _body = GetComponent<SettlerBody>();
            _hand = GetComponent<VisEquipment>().m_rightHand;

            // A server without a screen cannot paint.
            _canShow = _hand != null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
        }

        /// <summary>After the animation has moved the hand.</summary>
        private void LateUpdate()
        {
            if (!_canShow)
            {
                return;
            }

            StrikeReason wanted = _body.IsDead() ? StrikeReason.None : _body.Sign;
            if (wanted != _shown)
            {
                Show(wanted);
            }

            if (_shown != StrikeReason.None)
            {
                FollowHand();
            }
        }

        private void Show(StrikeReason reason)
        {
            _shown = reason;
            if (reason != StrikeReason.None)
            {
                _sign = _sign != null ? _sign : Build();
                Material paper = PaperFor(reason);
                _papers.ForEach(side => side.sharedMaterial = paper);
            }

            if (_sign != null)
            {
                _sign.gameObject.SetActive(reason != StrikeReason.None);
            }
        }

        /// <summary>Always upright, so that the picture can be read whatever the arm does.</summary>
        private void FollowHand()
        {
            const float swayDegrees = 4f;
            const float swaySpeed = 2.5f;
            float sway = Mathf.Sin(Time.time * swaySpeed + GetInstanceID() % 10) * swayDegrees;
            _sign.SetPositionAndRotation(_hand.position, Quaternion.Euler(0f, transform.eulerAngles.y, sway));
        }

        private Transform Build()
        {
            Transform sign = new GameObject("strike sign").transform;
            sign.SetParent(transform, false);
            Material wood = ZNetScene.instance.GetPrefab("sign").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            AddPart(sign, PrimitiveType.Cube, s_poleMiddle, s_poleSize, 0f).sharedMaterial = wood;
            AddPart(sign, PrimitiveType.Cube, s_boardMiddle, s_boardSize, 0f).sharedMaterial = wood;
            AddPaper(sign, 0f);
            AddPaper(sign, 180f);
            return sign;
        }

        /// <param name="turn">In degrees. A flat picture can only be seen from one side, so there are two.</param>
        private void AddPaper(Transform sign, float turn)
        {
            const float aboveWood = 0.004f;
            Vector3 outwards = Quaternion.Euler(0f, turn, 0f) * Vector3.back;
            _papers.Add(AddPart(sign, PrimitiveType.Quad, s_boardMiddle + outwards * (s_boardSize.z * 0.5f + aboveWood), new Vector3(PaperSize, PaperSize, 1f), turn));
        }

        private MeshRenderer AddPart(Transform sign, PrimitiveType shape, Vector3 place, Vector3 size, float turn)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            DestroyImmediate(part.GetComponent<Collider>());
            part.layer = gameObject.layer;
            part.transform.SetParent(sign, false);
            part.transform.localPosition = place;
            part.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            part.transform.localScale = size;
            return part.GetComponent<MeshRenderer>();
        }

        private static Material PaperFor(StrikeReason reason)
        {
            if (!s_papers.TryGetValue(reason, out Material paper) || paper == null)
            {
                paper = MakePaper(Paint(IconOf(reason)));
                s_papers[reason] = paper;
            }

            return paper;
        }

        /// <summary>The cooked meat has the plain material of Unity without extras, which follows the light of the day.</summary>
        private static Material MakePaper(Texture2D picture)
        {
            Material paper = new Material(ZNetScene.instance.GetPrefab(FoodPrefab).GetComponentInChildren<MeshRenderer>(true).sharedMaterial)
            {
                hideFlags = HideFlags.HideAndDontSave,
                color = Color.white,
            };
            paper.mainTexture = picture;
            paper.mainTextureScale = Vector2.one;
            paper.mainTextureOffset = Vector2.zero;
            return paper;
        }

        private static Sprite IconOf(StrikeReason reason)
        {
            return reason == StrikeReason.Bed
                ? ZNetScene.instance.GetPrefab(BedPrefab).GetComponent<Piece>().m_icon
                : ZNetScene.instance.GetPrefab(FoodPrefab).GetComponent<ItemDrop>().m_itemData.GetIcon();
        }

        private static Texture2D Paint(Sprite sprite)
        {
            Texture2D icon = WindowArt.CopyOf(sprite);
            Texture2D picture = new Texture2D(PictureSize, PictureSize, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < PictureSize * PictureSize; i++)
            {
                picture.SetPixel(i % PictureSize, i / PictureSize, SignPicture.PixelAt(i % PictureSize, i / PictureSize, PictureSize, (across, up) => icon.GetPixelBilinear(across, up)));
            }

            picture.Apply();
            Destroy(icon);
            return picture;
        }
    }
}

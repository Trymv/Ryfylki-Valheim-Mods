using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiBuildables.Pieces
{
    /// <summary>
    /// Makes the wooden door of the game 3 m high: 2.5 m for the door and its posts, and a beam of half a metre on top. The parts
    /// are changed and not made again, so that the door keeps its own animation. The bottom stays where it was.
    /// </summary>
    internal static class TallDoorModel
    {
        public const string NewLook = "New";
        public const string WornLook = "Worn";

        /// <summary>Turned by the animation, with its origin at the hinge.</summary>
        public const string DoorPart = "door";

        private const string SnowPart = "pole_top_snow";
        private const string SecondSnowPart = "pole_top_snow (1)";
        private const string SnapPointAtTop = "$hud_snappoint_top";

        private const float Width = 2f;
        private const float NormalHeight = 2f;
        private const float Bottom = -NormalHeight * 0.5f;
        private const float PostHeight = 2.5f;
        private const float BeamHeight = 0.5f;
        private const float AddedHeight = PostHeight + BeamHeight - NormalHeight;

        /// <summary>Keeps the door from touching the beam.</summary>
        private const float GapAboveDoor = 0.01f;

        /// <summary>The mesh of the snow is a bit more than 1 m wide.</summary>
        private const float SnowMeshWidth = 1.136f;

        private static readonly string[] s_posts = { "plank", "plank (3)" };
        private static readonly string[] s_doorPlanks = { "plank (1)", "plank (2)", "plank (3)" };

        public static void Raise(GameObject prefab)
        {
            Transform piece = prefab.transform;
            List<Renderer> beams = new[] { NewLook, WornLook }.Select(look => RaiseFrame(Part(piece, look))).ToList();
            RaiseDoor(Part(piece, DoorPart));
            RaiseSnow(Part(piece, SnowPart));
            RaiseSnapPoints(piece);
            AddToDetailLevels(prefab.GetComponent<LODGroup>(), beams);
            prefab.GetComponent<WearNTear>().m_comOffset += Vector3.up * (AddedHeight * 0.5f);
        }

        /// <summary>Only the looks, for the picture in the menu.</summary>
        public static GameObject CreateExample(GameObject prefab)
        {
            GameObject example = new GameObject(prefab.name);
            Object.Instantiate(Part(prefab.transform, NewLook), example.transform, false);
            Object.Instantiate(Part(prefab.transform, DoorPart), example.transform, false);
            return example;
        }

        /// <returns>The new beam.</returns>
        private static Renderer RaiseFrame(Transform look)
        {
            foreach (string post in s_posts)
            {
                Stretch(Part(look, post), PostHeight);
            }

            Transform beam = Object.Instantiate(Part(look, s_posts[0]), look, false);
            beam.name = "beam";
            beam.localPosition = Vector3.up * (Bottom + PostHeight + (BeamHeight * 0.5f));
            beam.localRotation = Quaternion.Euler(0f, 0f, 90f) * beam.localRotation;
            beam.localScale = new Vector3(beam.localScale.x, BeamHeight, Width);
            return beam.GetComponent<Renderer>();
        }

        private static void RaiseDoor(Transform door)
        {
            foreach (string plank in s_doorPlanks)
            {
                Stretch(Part(door, plank), PostHeight - GapAboveDoor);
            }

            BoxCollider box = door.GetComponent<BoxCollider>();
            float boxBottom = box.center.y - (box.size.y * 0.5f);
            float boxTop = Bottom + PostHeight - GapAboveDoor;
            box.size = new Vector3(box.size.x, boxTop - boxBottom, box.size.z);
            box.center = new Vector3(box.center.x, (boxTop + boxBottom) * 0.5f, box.center.z);
        }

        /// <summary>The planks are cubes of 1 m whose Z points up. They stand on the bottom of the piece.</summary>
        private static void Stretch(Transform plank, float height)
        {
            Vector3 position = plank.localPosition;
            plank.localPosition = new Vector3(position.x, Bottom + (height * 0.5f), position.z);
            plank.localScale = new Vector3(plank.localScale.x, plank.localScale.y, height);
        }

        /// <summary>The game has a heap on each post. Here one lies along the whole beam.</summary>
        private static void RaiseSnow(Transform snow)
        {
            Part(snow, SecondSnowPart).gameObject.SetActive(false);
            snow.localPosition = new Vector3(0f, snow.localPosition.y + AddedHeight, snow.localPosition.z);
            snow.localScale = new Vector3(Width / SnowMeshWidth, snow.localScale.y, snow.localScale.z);
        }

        private static void RaiseSnapPoints(Transform piece)
        {
            foreach (Transform point in piece.Cast<Transform>().Where(child => child.name.StartsWith(SnapPointAtTop)))
            {
                point.localPosition += Vector3.up * AddedHeight;
            }
        }

        private static void AddToDetailLevels(LODGroup group, List<Renderer> added)
        {
            if (group != null)
            {
                LOD[] levels = group.GetLODs();
                for (int i = 0; i < levels.Length; i++)
                {
                    levels[i].renderers = levels[i].renderers.Concat(added).ToArray();
                }

                group.SetLODs(levels);
                group.RecalculateBounds();
            }
        }

        private static Transform Part(Transform parent, string name)
        {
            Transform part = parent.Find(name);
            return part != null ? part : throw new MissingReferenceException($"{parent.name} has no part {name}");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>
    /// One 64 x 64 m part of the ground, with the changes that players have made to it. The changes are saved by the
    /// game itself, so they stay without this mod.
    /// </summary>
    internal sealed class TerrainZone
    {
        private static readonly AccessTools.FieldRef<TerrainComp, bool[]> HeightFlags = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedHeight");
        private static readonly AccessTools.FieldRef<TerrainComp, float[]> LevelDeltas = AccessTools.FieldRefAccess<TerrainComp, float[]>("m_levelDelta");
        private static readonly AccessTools.FieldRef<TerrainComp, float[]> SmoothDeltas = AccessTools.FieldRefAccess<TerrainComp, float[]>("m_smoothDelta");
        private static readonly AccessTools.FieldRef<TerrainComp, bool[]> PaintFlags = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedPaint");
        private static readonly AccessTools.FieldRef<TerrainComp, Color[]> Paints = AccessTools.FieldRefAccess<TerrainComp, Color[]>("m_paintMask");
        private static readonly AccessTools.FieldRef<TerrainComp, bool[]> SnowFlags = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_snowSettled");
        private static readonly AccessTools.FieldRef<TerrainComp, ZNetView> Views = AccessTools.FieldRefAccess<TerrainComp, ZNetView>("m_nview");
        private static readonly Action<TerrainComp, bool> SaveChanges =
            AccessTools.MethodDelegate<Action<TerrainComp, bool>>(AccessTools.Method(typeof(TerrainComp), "Save"));

        private readonly Heightmap _heightmap;

        /// <summary>Null as long as nobody has changed this part of the ground.</summary>
        private readonly TerrainComp _changes;

        private TerrainZone(Heightmap heightmap, TerrainComp changes)
        {
            _heightmap = heightmap;
            _changes = changes;
        }

        public Vector3 Position => _heightmap.transform.position;

        /// <summary>Number of height points along each side. The last ones are shared with the next zone.</summary>
        public int PointsPerSide => _heightmap.m_width + 1;

        public static List<TerrainZone> FindForReading(Vector3 centre, float reach)
        {
            return FindHeightmaps(centre, reach)
                .ConvertAll(heightmap => new TerrainZone(heightmap, TerrainComp.FindTerrainCompiler(heightmap.transform.position)));
        }

        /// <summary>Also takes over the zones, so that changes happen at once instead of at another player's computer.</summary>
        public static List<TerrainZone> FindForChanging(Vector3 centre, float reach)
        {
            List<TerrainZone> zones = FindHeightmaps(centre, reach)
                .ConvertAll(heightmap => new TerrainZone(heightmap, heightmap.GetAndCreateTerrainCompiler()));
            zones.RemoveAll(zone => zone._changes == null || Views(zone._changes) == null || !Views(zone._changes).IsValid() || HeightFlags(zone._changes) == null);
            zones.ForEach(zone => Views(zone._changes).ClaimOwnership());
            return zones;
        }

        public Vector2 PointAt(int x, int y)
        {
            int half = _heightmap.m_width / 2;
            return new Vector2(Position.x + ((x - half) * _heightmap.m_scale), Position.z + ((y - half) * _heightmap.m_scale));
        }

        /// <summary>The paint has its own grid, half a metre to the side of the height points.</summary>
        public Vector2 PaintPointAt(int x, int y) => PointAt(x, y) + (Vector2.one * 0.5f);

        public float HeightAt(int x, int y) => _heightmap.GetHeight(x, y) + Position.y;

        public float ChangeAt(int x, int y)
        {
            int index = IndexOf(x, y);
            return _changes == null || LevelDeltas(_changes) == null
                ? 0f
                : Mathf.Clamp(LevelDeltas(_changes)[index] + SmoothDeltas(_changes)[index], -TerrainLimit.Largest, TerrainLimit.Largest);
        }

        public void SetChange(int x, int y, float change)
        {
            int index = IndexOf(x, y);
            LevelDeltas(_changes)[index] = Mathf.Clamp(change, -TerrainLimit.Largest, TerrainLimit.Largest);
            SmoothDeltas(_changes)[index] = 0f;
            HeightFlags(_changes)[index] = true;
        }

        /// <summary>The game only lets smoothing move the ground up to one metre in total.</summary>
        public void Smooth(int x, int y, float difference)
        {
            int index = IndexOf(x, y);
            SmoothDeltas(_changes)[index] = Mathf.Clamp(SmoothDeltas(_changes)[index] + difference, -1f, 1f);
            HeightFlags(_changes)[index] = true;
        }

        public Color PaintAt(int x, int y) => _heightmap.GetPaintMask(x, y);

        public void Paint(int x, int y, Color color, float strength)
        {
            Color old = _heightmap.GetPaintMask(x, y);
            Color mixed = Color.Lerp(old, color, strength);
            mixed.a = old.a;
            SetPaint(x, y, mixed);
        }

        /// <summary>In the Deep North the game keeps the depth of the snow where it keeps cultivated ground elsewhere.</summary>
        public void ChangeSnow(int x, int y, float change)
        {
            Color paint = _heightmap.GetPaintMask(x, y);
            paint.g = Mathf.Clamp01(paint.g + change);
            SetPaint(x, y, paint);
        }

        private void SetPaint(int x, int y, Color paint)
        {
            int index = IndexOf(x, y);
            Paints(_changes)[index] = paint;
            PaintFlags(_changes)[index] = true;
            SnowFlags(_changes)[index] = false;
        }

        public void Save()
        {
            SaveChanges(_changes, false);
            _heightmap.Poke(1, false);
        }

        public TerrainSnapshot TakeSnapshot() => new TerrainSnapshot(
            (bool[])HeightFlags(_changes).Clone(),
            (float[])LevelDeltas(_changes).Clone(),
            (float[])SmoothDeltas(_changes).Clone(),
            (bool[])PaintFlags(_changes).Clone(),
            (Color[])Paints(_changes).Clone());

        public void Restore(IEnumerable<TerrainPoint> points)
        {
            foreach (TerrainPoint point in points)
            {
                HeightFlags(_changes)[point.Index] = point.HasHeight;
                LevelDeltas(_changes)[point.Index] = point.Level;
                SmoothDeltas(_changes)[point.Index] = point.Smooth;
                PaintFlags(_changes)[point.Index] = point.HasPaint;
                Paints(_changes)[point.Index] = point.Paint;
            }

            Save();
        }

        private static List<Heightmap> FindHeightmaps(Vector3 centre, float reach)
        {
            List<Heightmap> heightmaps = new List<Heightmap>();
            Heightmap.FindHeightmap(centre, reach, heightmaps);
            return heightmaps.Where(heightmap => !heightmap.IsDistantLod).ToList();
        }

        private int IndexOf(int x, int y) => (y * PointsPerSide) + x;
    }

    /// <summary>All changes at one point of the ground.</summary>
    internal readonly struct TerrainPoint
    {
        public TerrainPoint(TerrainSnapshot snapshot, int index)
        {
            Index = index;
            HasHeight = snapshot.HeightFlags[index];
            Level = snapshot.Levels[index];
            Smooth = snapshot.Smooths[index];
            HasPaint = snapshot.PaintFlags[index];
            Paint = snapshot.Paints[index];
        }

        public int Index { get; }

        public bool HasHeight { get; }

        public float Level { get; }

        public float Smooth { get; }

        public bool HasPaint { get; }

        public Color Paint { get; }
    }

    internal sealed class TerrainSnapshot
    {
        public TerrainSnapshot(bool[] heightFlags, float[] levels, float[] smooths, bool[] paintFlags, Color[] paints)
        {
            HeightFlags = heightFlags;
            Levels = levels;
            Smooths = smooths;
            PaintFlags = paintFlags;
            Paints = paints;
        }

        public bool[] HeightFlags { get; }

        public float[] Levels { get; }

        public float[] Smooths { get; }

        public bool[] PaintFlags { get; }

        public Color[] Paints { get; }

        public List<int> FindDifferences(TerrainSnapshot other)
        {
            return Enumerable.Range(0, Levels.Length).Where(i => !IsSame(other, i)).ToList();
        }

        private bool IsSame(TerrainSnapshot other, int i)
        {
            return HeightFlags[i] == other.HeightFlags[i] && PaintFlags[i] == other.PaintFlags[i]
                && Levels[i].Equals(other.Levels[i]) && Smooths[i].Equals(other.Smooths[i]) && Paints[i].Equals(other.Paints[i]);
        }
    }
}

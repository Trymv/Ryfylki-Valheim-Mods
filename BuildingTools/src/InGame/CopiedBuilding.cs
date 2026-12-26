using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace RyfylkiBuildingTools.InGame
{
    /// <summary>A copied room. Positions are relative to the middle of its floor.</summary>
    internal sealed class CopiedBuilding
    {
        private const string FirstLine = "Ryfylki - Building Tools copy 1";
        private const string OutlineLabel = "outline";
        private const char Separator = ';';

        public CopiedBuilding(IReadOnlyList<Vector2> outline, IReadOnlyList<PlannedPiece> pieces)
        {
            Outline = outline;
            Pieces = pieces;
        }

        /// <summary>The walls of the room seen from above, used to find the highest ground.</summary>
        public IReadOnlyList<Vector2> Outline { get; }

        /// <summary>Sorted from the ground up, so everything has support when it is built.</summary>
        public IReadOnlyList<PlannedPiece> Pieces { get; }

        /// <summary>Kept in a file, so a building can be placed in another world or after a restart.</summary>
        public void Save(string path)
        {
            IEnumerable<string> lines = new[]
            {
                FirstLine,
                Join(Outline.SelectMany(corner => new[] { corner.x, corner.y }).Select(Format).Prepend(OutlineLabel))
            }.Concat(Pieces.Select(ToLine));
            File.WriteAllLines(path, lines);
        }

        /// <summary>Returns null when there is no usable file. Pieces from mods that are gone are left out.</summary>
        public static CopiedBuilding Load(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                string[] lines = File.ReadAllLines(path);
                float[] numbers = lines[1].Split(Separator).Skip(1).Select(Parse).ToArray();
                List<Vector2> outline = Enumerable.Range(0, numbers.Length / 2)
                    .Select(i => new Vector2(numbers[i * 2], numbers[(i * 2) + 1]))
                    .ToList();
                List<PlannedPiece> pieces = lines.Skip(2).Select(FromLine).Where(piece => piece.Piece != null).ToList();
                bool isUsable = lines[0] == FirstLine && outline.Count >= 3 && pieces.Count > 0;
                return isUsable ? new CopiedBuilding(outline, pieces) : null;
            }
            catch (Exception exception) when (exception is IOException || exception is FormatException || exception is IndexOutOfRangeException)
            {
                BuildingToolsPlugin.Log.LogWarning($"Could not read the copied room in {path}: {exception.Message}");
                return null;
            }
        }

        private static string ToLine(PlannedPiece piece)
        {
            Vector3 position = piece.Position;
            Quaternion rotation = piece.Rotation;
            string shape = piece.SavedShape == null ? string.Empty : Convert.ToBase64String(piece.SavedShape);
            float[] numbers = new[] { position.x, position.y, position.z, rotation.x, rotation.y, rotation.z, rotation.w };
            return Join(numbers.Select(Format).Prepend(piece.Piece.name).Append(shape));
        }

        private static PlannedPiece FromLine(string line)
        {
            string[] fields = line.Split(Separator);
            float[] numbers = fields.Skip(1).Take(7).Select(Parse).ToArray();
            byte[] shape = fields[8].Length == 0 ? null : Convert.FromBase64String(fields[8]);
            return new PlannedPiece(
                new Vector3(numbers[0], numbers[1], numbers[2]),
                new Quaternion(numbers[3], numbers[4], numbers[5], numbers[6]),
                shape)
            {
                Piece = ZNetScene.instance.GetPrefab(fields[0])?.GetComponent<Piece>()
            };
        }

        private static string Join(IEnumerable<string> fields) => string.Join(Separator.ToString(), fields);

        private static string Format(float number) => number.ToString("R", CultureInfo.InvariantCulture);

        private static float Parse(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    }
}

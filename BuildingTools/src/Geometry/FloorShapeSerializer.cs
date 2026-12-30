using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RyfylkiBuildingTools.Geometry
{
    /// <summary>From where the shape of a cut piece is seen.</summary>
    public enum CutView
    {
        /// <summary>x and z of the piece. For floors, roofs and shortened walls.</summary>
        Above,

        /// <summary>y and z of the piece. For poles.</summary>
        Side,

        /// <summary>x and y of the piece. For walls under a sloping roof.</summary>
        Front
    }

    /// <summary>Turns the shape of a cut piece into bytes that are saved with the piece in the world file.</summary>
    public static class FloorShapeSerializer
    {
        private const byte VersionWithoutHeights = 1;
        private const byte CurrentVersion = 2;

        // Same layout as version 2, but seen from another direction.
        private const byte VersionSeenFromSide = 3;
        private const byte VersionSeenFromFront = 4;
        private const int MostPointsPerPart = 64;

        public static byte[] Serialize(IReadOnlyCollection<TilePart> parts, CutView view = CutView.Above)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(VersionFor(view));
                writer.Write((ushort)parts.Count);
                foreach (TilePart part in parts)
                {
                    WritePart(writer, part);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>Returns null when the data is damaged or made by a newer version.</summary>
        public static List<TilePart> Deserialize(byte[] data, out CutView view)
        {
            view = CutView.Above;
            try
            {
                using (BinaryReader reader = new BinaryReader(new MemoryStream(data)))
                {
                    byte version = reader.ReadByte();
                    view = ViewOf(version);
                    return version >= VersionWithoutHeights && version <= VersionSeenFromFront ? ReadParts(reader, version) : null;
                }
            }
            catch (Exception exception) when (exception is IOException || exception is InvalidDataException)
            {
                return null;
            }
        }

        private static byte VersionFor(CutView view)
        {
            switch (view)
            {
                case CutView.Side:
                    return VersionSeenFromSide;
                case CutView.Front:
                    return VersionSeenFromFront;
                default:
                    return CurrentVersion;
            }
        }

        private static CutView ViewOf(byte version)
        {
            switch (version)
            {
                case VersionSeenFromSide:
                    return CutView.Side;
                case VersionSeenFromFront:
                    return CutView.Front;
                default:
                    return CutView.Above;
            }
        }

        private static List<TilePart> ReadParts(BinaryReader reader, byte version)
        {
            int partCount = reader.ReadUInt16();
            List<TilePart> parts = new List<TilePart>();
            for (int i = 0; i < partCount; i++)
            {
                parts.Add(ReadPart(reader, version));
            }

            return parts;
        }

        private static void WritePart(BinaryWriter writer, TilePart part)
        {
            WriteVector(writer, part.ModelOffset);
            writer.Write(part.ModelHeight);
            writer.Write((byte)part.Polygon.Points.Count);
            for (int i = 0; i < part.Polygon.Points.Count; i++)
            {
                WriteVector(writer, part.Polygon.Points[i]);
                writer.Write((byte)part.Polygon.EdgeKinds[i]);
            }
        }

        private static TilePart ReadPart(BinaryReader reader, byte version)
        {
            Vector2 modelOffset = ReadVector(reader);
            float modelHeight = version == VersionWithoutHeights ? 0f : reader.ReadSingle();
            int pointCount = reader.ReadByte();
            if (pointCount < 3 || pointCount > MostPointsPerPart)
            {
                throw new InvalidDataException("A floor part has an impossible number of corners.");
            }

            Vector2[] points = new Vector2[pointCount];
            EdgeKind[] edgeKinds = new EdgeKind[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                points[i] = ReadVector(reader);
                edgeKinds[i] = (EdgeKind)reader.ReadByte();
            }

            return new TilePart(new ConvexPolygon(points, edgeKinds), modelOffset, modelHeight);
        }

        private static void WriteVector(BinaryWriter writer, Vector2 vector)
        {
            writer.Write(vector.x);
            writer.Write(vector.y);
        }

        private static Vector2 ReadVector(BinaryReader reader) => new Vector2(reader.ReadSingle(), reader.ReadSingle());
    }
}

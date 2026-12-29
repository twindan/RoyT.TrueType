using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Variations
{
    /// <summary>
    /// One region and its explicit glyph or control value adjustments.
    /// </summary>
    public sealed class TupleVariation
    {
        public IReadOnlyList<float> PeakTuple { get; init; } = [];
        public IReadOnlyList<float> IntermediateStartTuple { get; init; } = [];
        public IReadOnlyList<float> IntermediateEndTuple { get; init; } = [];

        /// <summary>
        /// Glyph point numbers or CVT indices. An empty list denotes all points or values.
        /// </summary>
        public IReadOnlyList<int> PointNumbers { get; init; } = [];

        /// <summary>
        /// CVT deltas for cvar, or X deltas for gvar.
        /// </summary>
        public IReadOnlyList<short> Deltas { get; init; } = [];
        public IReadOnlyList<short> YDeltas { get; init; } = [];

        internal static float[] ReadTuple(FontReader reader, int axisCount, long end)
        {
            if (reader.Position + 2L * axisCount > end)
            {
                throw new InvalidDataException("Truncated variation tuple");
            }

            var coordinates = new float[axisCount];
            for (int i = 0; i < axisCount; i++)
            {
                coordinates[i] = reader.ReadF2Dot14BigEndian();
            }

            return coordinates;
        }

        // The cvar offset includes its four version bytes. Glyph offsets start at the count.
        internal static TupleVariation[] ReadStore(FontReader reader, long start, long end, int axisCount,
            IReadOnlyList<IReadOnlyList<float>>? sharedTuples = null)
        {
            bool isGlyph = sharedTuples != null;
            if (reader.Position + 4 > end || axisCount < 0 || axisCount > ushort.MaxValue)
            {
                throw new InvalidDataException("Invalid tuple variation store");
            }

            var flags = reader.ReadUInt16BigEndian();
            int count = flags & 0xfff;
            long dataStart = start + reader.ReadUInt16BigEndian();
            long header = reader.Position;
            if (header + 4 * count > dataStart || dataStart > end)
            {
                throw new InvalidDataException("Invalid tuple variation data offset");
            }

            reader.Seek(dataStart);
            var sharedPoints = (flags & 0x8000) != 0 ? ReadPoints(reader, end) : Array.Empty<int>();
            var variations = new TupleVariation[count];
            for (int i = 0; i < count; i++)
            {
                long data = reader.Position;
                reader.Seek(header);
                if (header + 4 > dataStart)
                {
                    throw new InvalidDataException("Truncated tuple variation header");
                }

                long dataEnd = data + reader.ReadUInt16BigEndian();
                int index = reader.ReadUInt16BigEndian();
                if (dataEnd > end)
                {
                    throw new InvalidDataException("Truncated tuple variation data");
                }

                IReadOnlyList<float> peak;
                if ((index & 0x8000) != 0)
                {
                    peak = ReadTuple(reader, axisCount, dataStart);
                }
                else if (sharedTuples != null && (index & 0xfff) < sharedTuples.Count)
                {
                    peak = sharedTuples[index & 0xfff];
                }
                else
                {
                    throw new InvalidDataException("Missing variation peak tuple");
                }

                bool intermediate = (index & 0x4000) != 0;
                var lower = intermediate ? ReadTuple(reader, axisCount, dataStart) : Array.Empty<float>();
                var upper = intermediate ? ReadTuple(reader, axisCount, dataStart) : Array.Empty<float>();
                header = reader.Position;

                reader.Seek(data);
                var points = (index & 0x2000) != 0 ? ReadPoints(reader, dataEnd) : sharedPoints;
                var deltas = ReadDeltas(reader, dataEnd, isGlyph ? 2 : 1, points.Length);
                int length = isGlyph ? deltas.Count / 2 : deltas.Count;
                variations[i] = new()
                {
                    PeakTuple = peak,
                    IntermediateStartTuple = lower,
                    IntermediateEndTuple = upper,
                    PointNumbers = points,
                    Deltas = deltas.GetRange(0, length),
                    YDeltas = isGlyph ? deltas.GetRange(length, length) : Array.Empty<short>(),
                };
            }

            return variations;
        }

        private static byte ReadByte(FontReader reader, long end)
        {
            if (reader.Position >= end)
            {
                throw new InvalidDataException("Truncated packed point data");
            }

            return reader.ReadByte();
        }

        private static int[] ReadPoints(FontReader reader, long end)
        {
            int count = ReadByte(reader, end);
            if ((count & 0x80) != 0)
            {
                count = ((count & 0x7f) << 8) | ReadByte(reader, end);
            }

            var points = new int[count];
            int point = 0;
            int i = 0;
            while (i < count)
            {
                int control = ReadByte(reader, end);
                int run = (control & 0x7f) + 1;
                bool words = (control & 0x80) != 0;
                if (i + run > count || reader.Position + run * (words ? 2 : 1) > end)
                {
                    throw new InvalidDataException("Invalid packed point run");
                }

                for (int j = 0; j < run; j++)
                {
                    point += words ? reader.ReadUInt16BigEndian() : reader.ReadByte();
                    points[i++] = point;
                }
            }

            return points;
        }

        private static List<short> ReadDeltas(FontReader reader, long end, int dimensions, int pointCount)
        {
            // All-point tuples omit the point count. The declared tuple size bounds both streams.
            var deltas = new List<short>();
            while (reader.Position < end)
            {
                int control = reader.ReadByte();
                int run = (control & 0x3f) + 1;
                int size = (control & 0x80) != 0 ? 0 : (control & 0x40) != 0 ? 2 : 1;
                if (reader.Position + size * run > end ||
                    deltas.Count + run > dimensions * (pointCount == 0 ? 65540 : pointCount))
                {
                    throw new InvalidDataException("Invalid packed delta run");
                }

                for (int i = 0; i < run; i++)
                {
                    deltas.Add(size switch
                    {
                        0 => 0,
                        1 => reader.ReadSByte(),
                        _ => reader.ReadInt16BigEndian(),
                    });
                }
            }

            if (deltas.Count % dimensions != 0 || (pointCount != 0 && deltas.Count != dimensions * pointCount))
            {
                throw new InvalidDataException("Unexpected tuple delta count");
            }

            return deltas;
        }
    }
}

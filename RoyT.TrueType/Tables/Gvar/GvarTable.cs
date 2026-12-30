using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Gvar
{
    /// <summary>
    /// Glyph Variations Table
    /// </summary>
    public sealed class GvarTable
    {
        public static GvarTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            long start = entry.Offset;
            long end = start + entry.Length;
            if (entry.Length < 20)
            {
                throw new InvalidDataException("Invalid gvar table length");
            }

            using var bounds = reader.EnterTable(entry);
            var majorVersion = reader.ReadUInt16BigEndian();
            var minorVersion = reader.ReadUInt16BigEndian();
            if (majorVersion != 1)
            {
                return Empty;
            }

            var axisCount = reader.ReadUInt16BigEndian();
            var sharedCount = reader.ReadUInt16BigEndian();
            var sharedOffset = reader.ReadUInt32BigEndian();
            var glyphCount = reader.ReadUInt16BigEndian();
            var flags = (GvarFlags)reader.ReadUInt16BigEndian();
            var dataOffset = reader.ReadUInt32BigEndian();
            bool longOffsets = (flags & GvarFlags.LongOffsets) != 0;
            int headerSize = 20 + (glyphCount + 1) * (longOffsets ? 4 : 2);
            if (dataOffset < headerSize || dataOffset > entry.Length ||
                (sharedCount > 0 && (sharedOffset < headerSize || sharedOffset + 2L * axisCount * sharedCount > entry.Length)))
            {
                throw new InvalidDataException("Invalid gvar array offset");
            }

            var offsets = new int[glyphCount + 1];
            for (int i = 0; i < offsets.Length; i++)
            {
                uint offset = longOffsets ? reader.ReadUInt32BigEndian() : reader.ReadUInt16BigEndian() * 2u;
                if (offset > int.MaxValue || start + dataOffset + offset > end || (i > 0 && offset < offsets[i - 1]))
                {
                    throw new InvalidDataException("Invalid glyph variation data offset");
                }

                offsets[i] = (int)offset;
            }

            var tuples = new float[sharedCount][];
            if (sharedCount > 0)
            {
                reader.Seek(start + sharedOffset);
                for (int i = 0; i < sharedCount; i++)
                {
                    tuples[i] = TupleVariation.ReadTuple(reader, axisCount, end);
                }
            }

            // Keep packed bytes so glyphs can be decoded after the font stream is closed.
            reader.Seek(start + dataOffset);
            return new()
            {
                MajorVersion = majorVersion,
                MinorVersion = minorVersion,
                AxisCount = axisCount,
                GlyphCount = glyphCount,
                Flags = flags,
                SharedTuples = tuples,
                GlyphVariationDataOffsets = offsets,
                GlyphData = reader.ReadBytes(offsets[glyphCount]),
            };
        }

        public static GvarTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public ushort AxisCount { get; init; }
        public ushort GlyphCount { get; init; }
        public GvarFlags Flags { get; init; }
        public IReadOnlyList<IReadOnlyList<float>> SharedTuples { get; init; } = Array.Empty<IReadOnlyList<float>>();
        public IReadOnlyList<int> GlyphVariationDataOffsets { get; init; } = Array.Empty<int>();
        private byte[] GlyphData { get; init; } = [];

        /// <summary>
        /// Decodes explicit point deltas for one glyph, without inferring omitted outline points.
        /// </summary>
        public IReadOnlyList<TupleVariation> GetGlyphVariations(int glyphId)
        {
            if (glyphId < 0 || glyphId >= GlyphCount)
            {
                throw new ArgumentOutOfRangeException(nameof(glyphId));
            }

            int offset = GlyphVariationDataOffsets[glyphId];
            int length = GlyphVariationDataOffsets[glyphId + 1] - offset;
            if (length == 0)
            {
                return Array.Empty<TupleVariation>();
            }

            using var reader = new FontReader(new MemoryStream(GlyphData, offset, length, false));
            return TupleVariation.ReadStore(reader, 0, length, AxisCount, SharedTuples);
        }
    }
}

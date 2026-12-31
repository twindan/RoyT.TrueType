using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Variations
{
    public sealed class DeltaSetIndexMap
    {
        internal static DeltaSetIndexMap ReadMetricMap(FontReader reader, TableRecordEntry entry, uint offset, int headerSize)
        {
            if (offset == 0) return Empty;
            if (offset < headerSize || (long)offset + 4 > entry.Length)
                throw new InvalidDataException($"Invalid {entry.Tag} mapping offset");

            reader.Seek((long)entry.Offset + offset);
            return FromReader(reader, (long)entry.Offset + entry.Length);
        }

        internal static DeltaSetIndexMap FromReader(FontReader reader, long end, bool allowLongCount = false)
        {
            // COLR also permits map format 1 with a 32-bit entry count.
            var format = reader.ReadByte();
            if (format > (allowLongCount ? 1 : 0) || reader.Position + (format == 0 ? 3 : 5) > end)
            {
                throw new InvalidDataException("Invalid delta-set index map header");
            }

            var entryFormat = reader.ReadByte();
            var count = format == 0 ? reader.ReadUInt16BigEndian() : reader.ReadUInt32BigEndian();
            int size = ((entryFormat >> 4) & 3) + 1;
            int innerBits = (entryFormat & 15) + 1;
            uint mask = (1u << innerBits) - 1;
            if (count > int.MaxValue || innerBits > size * 8 || reader.Position + (long)size * count > end)
            {
                throw new InvalidDataException("Invalid delta-set index map entries");
            }

            var entries = new DeltaSetIndex[count];
            for (int i = 0; i < count; i++)
            {
                uint packed = 0;
                for (int j = 0; j < size; j++)
                {
                    packed = (packed << 8) | reader.ReadByte();
                }

                uint outer = packed >> innerBits;
                if (outer > ushort.MaxValue)
                {
                    throw new InvalidDataException("Invalid delta-set outer index");
                }

                entries[i] = new DeltaSetIndex((ushort)outer, (ushort)(packed & mask));
            }

            return new() { Entries = entries };
        }

        public static DeltaSetIndexMap Empty { get; } = new();
        public IReadOnlyList<DeltaSetIndex> Entries { get; init; } = Array.Empty<DeltaSetIndex>();

        /// <summary>
        /// Glyphs beyond the end of a short map reuse its last entry.
        /// </summary>
        public DeltaSetIndex GetIndex(ushort glyphId) => GetIndex((uint)glyphId);

        public DeltaSetIndex GetIndex(uint index) => Entries.Count == 0
            ? DeltaSetIndex.None
            : Entries[(int)Math.Min(index, (uint)Entries.Count - 1)];
    }
}

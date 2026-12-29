using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Variations
{
    public sealed class DeltaSetIndexMap
    {
        internal static DeltaSetIndexMap FromReader(FontReader reader, long end)
        {
            // Vertical metrics use map format 0 with a 16-bit entry count.
            if (reader.Position + 4 > end || reader.ReadByte() != 0)
            {
                throw new InvalidDataException("Invalid delta-set index map header");
            }

            var entryFormat = reader.ReadByte();
            var count = reader.ReadUInt16BigEndian();
            int size = ((entryFormat >> 4) & 3) + 1;
            int innerBits = (entryFormat & 15) + 1;
            uint mask = (1u << innerBits) - 1;
            if (innerBits > size * 8 || reader.Position + size * count > end)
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
        public DeltaSetIndex GetIndex(ushort glyphId) => Entries.Count == 0
            ? DeltaSetIndex.None
            : Entries[Math.Min(glyphId, Entries.Count - 1)];
    }
}

using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables
{
    public sealed class LocaTable
    {
        public static LocaTable FromReader(FontReader reader, TableRecordEntry entry, short format, ushort glyphCount)
        {
            using var bounds = reader.EnterTable(entry);
            if (format != 0 && format != 1)
                throw new InvalidDataException("Invalid head indexToLocFormat");

            reader.EnsureAvailable((glyphCount + 1) * (format == 0 ? 2 : 4));
            var offsets = new uint[glyphCount + 1];
            for (int i = 0; i < offsets.Length; i++)
            {
                offsets[i] = format == 0 ? reader.ReadUInt16BigEndian() * 2u : reader.ReadUInt32BigEndian();
                if (i > 0 && offsets[i] < offsets[i - 1])
                    throw new InvalidDataException("Decreasing loca offsets");
            }

            return new() { Offsets = offsets };
        }

        /// <summary>Byte offsets into glyf, including the final offset after the last glyph.</summary>
        public IReadOnlyList<uint> Offsets { get; init; } = [];

        public uint GetGlyphLength(int glyphId)
        {
            if (glyphId < 0 || glyphId >= Offsets.Count - 1)
                throw new ArgumentOutOfRangeException(nameof(glyphId));
            return Offsets[glyphId + 1] - Offsets[glyphId];
        }
    }
}

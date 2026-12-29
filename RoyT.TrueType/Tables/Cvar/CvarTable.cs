using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cvar
{
    /// <summary>
    /// Control Value Variations Table
    /// </summary>
    public sealed class CvarTable
    {
        public static CvarTable FromReader(FontReader reader, TableRecordEntry entry, int axisCount)
        {
            long end = (long)entry.Offset + entry.Length;
            if (entry.Length < 8 || end > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid cvar table length");
            }

            reader.Seek(entry.Offset);
            var majorVersion = reader.ReadUInt16BigEndian();
            var minorVersion = reader.ReadUInt16BigEndian();
            if (majorVersion != 1)
            {
                return Empty;
            }

            return new()
            {
                MajorVersion = majorVersion,
                MinorVersion = minorVersion,
                Variations = TupleVariation.ReadStore(reader, entry.Offset, end, axisCount),
            };
        }

        public static CvarTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<TupleVariation> Variations { get; init; } = Array.Empty<TupleVariation>();
    }
}

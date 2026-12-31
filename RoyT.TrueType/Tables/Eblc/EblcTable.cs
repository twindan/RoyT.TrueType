using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cblc;
using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Eblc
{
    public sealed class EblcTable
    {
        public static EblcTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 2) throw new NotSupportedException($"Unsupported EBLC version {major}.{minor}");

            return new()
            {
                MajorVersion = major,
                MinorVersion = minor,
                Strikes = BitmapSize.ReadStrikes(reader, entry),
            };
        }

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<BitmapSize> Strikes { get; init; } = [];
    }
}

using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cblc
{
    /// <summary>
    /// Color Bitmap Location Table
    /// </summary>
    public sealed class CblcTable
    {
        public static CblcTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            if (entry.Length < 8)
            {
                throw new InvalidDataException("Invalid CBLC table length");
            }

            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 3)
            {
                return Empty;
            }

            var strikes = BitmapSize.ReadStrikes(reader, entry);
            return new() { MajorVersion = major, MinorVersion = minor, Strikes = strikes };
        }

        public static CblcTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<BitmapSize> Strikes { get; init; } = Array.Empty<BitmapSize>();
    }
}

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
            long start = entry.Offset;
            long end = start + entry.Length;
            if (entry.Length < 8 || end > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid CBLC table length");
            }

            reader.Seek(start);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 3)
            {
                return Empty;
            }

            uint count = reader.ReadUInt32BigEndian();
            long headerSize = 8 + 48L * count;
            if (headerSize > entry.Length)
            {
                throw new InvalidDataException("Truncated CBLC bitmap sizes");
            }

            var strikes = new BitmapSize[count];
            for (int i = 0; i < strikes.Length; i++)
            {
                reader.Seek(start + 8 + 48L * i);
                strikes[i] = BitmapSize.FromReader(reader, start, headerSize, end);
            }

            return new() { MajorVersion = major, MinorVersion = minor, Strikes = strikes };
        }

        public static CblcTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<BitmapSize> Strikes { get; init; } = Array.Empty<BitmapSize>();
    }
}

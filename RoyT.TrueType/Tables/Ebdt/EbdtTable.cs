using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Eblc;
using System;
using System.IO;

namespace RoyT.TrueType.Tables.Ebdt
{
    public sealed class EbdtTable : BitmapDataTable
    {
        public static EbdtTable FromReader(FontReader reader, TableRecordEntry entry, EblcTable locations)
        {
            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 2) throw new NotSupportedException($"Unsupported EBDT version {major}.{minor}");
            if (entry.Length > int.MaxValue) throw new InvalidDataException("EBDT table too large");

            return new()
            {
                MajorVersion = major,
                MinorVersion = minor,
                Strikes = locations.Strikes,
                Data = reader.ReadBytes((int)entry.Length - 4),
            };
        }
    }
}

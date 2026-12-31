using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cblc;
using System.IO;

namespace RoyT.TrueType.Tables.Cbdt
{
    /// <summary>
    /// Color Bitmap Data Table
    /// </summary>
    public sealed class CbdtTable : BitmapDataTable
    {
        public static CbdtTable FromReader(FontReader reader, TableRecordEntry entry, CblcTable locations)
        {
            if (entry.Length < 4 || entry.Length > int.MaxValue)
            {
                throw new InvalidDataException("Invalid CBDT table length");
            }

            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 3)
            {
                return Empty;
            }

            // Retain encoded images so lookups work after the font stream closes.
            return new()
            {
                MajorVersion = major,
                MinorVersion = minor,
                Strikes = locations.Strikes,
                Data = reader.ReadBytes((int)entry.Length - 4),
            };
        }

        public static CbdtTable Empty { get; } = new();
    }
}

using RoyT.TrueType.IO;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables
{
    public sealed class PcltTable
    {
        /// <summary>Returns null for unsupported versions found in older printer fonts.</summary>
        public static PcltTable? FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 1) return null;

            var table = new PcltTable
            {
                MajorVersion = major,
                MinorVersion = minor,
                FontNumber = reader.ReadUInt32BigEndian(),
                Pitch = reader.ReadUInt16BigEndian(),
                XHeight = reader.ReadUInt16BigEndian(),
                Style = reader.ReadUInt16BigEndian(),
                TypeFamily = reader.ReadUInt16BigEndian(),
                CapHeight = reader.ReadUInt16BigEndian(),
                SymbolSet = reader.ReadUInt16BigEndian(),
                Typeface = reader.ReadAscii(16).TrimEnd(' ', '\0'),
                CharacterComplement = reader.ReadBytes(8),
                FileName = reader.ReadAscii(6).TrimEnd(' ', '\0'),
                StrokeWeight = reader.ReadSByte(),
                WidthType = reader.ReadSByte(),
                SerifStyle = reader.ReadByte(),
            };
            reader.ReadByte(); // Reserved
            return table;
        }

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public uint FontNumber { get; init; }
        public ushort Pitch { get; init; }
        public ushort XHeight { get; init; }
        public ushort Style { get; init; }
        public ushort TypeFamily { get; init; }
        public ushort CapHeight { get; init; }
        public ushort SymbolSet { get; init; }
        public string Typeface { get; init; } = string.Empty;
        public IReadOnlyList<byte> CharacterComplement { get; init; } = [];
        public string FileName { get; init; } = string.Empty;
        public sbyte StrokeWeight { get; init; }
        public sbyte WidthType { get; init; }
        public byte SerifStyle { get; init; }
    }
}

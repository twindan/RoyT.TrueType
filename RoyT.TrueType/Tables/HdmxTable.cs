using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables
{
    public sealed class HdmxTable
    {
        /// <summary>Returns null for stale records that cannot cover the maxp glyph count.</summary>
        public static HdmxTable? FromReader(FontReader reader, TableRecordEntry entry, ushort numGlyphs)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt16BigEndian();
            if (version != 0) throw new NotSupportedException($"Unsupported hdmx version {version}");

            var count = reader.ReadUInt16BigEndian();
            var size = reader.ReadUInt32BigEndian();
            if (count != 0 && (size < 4 || size % 4 != 0))
                throw new InvalidDataException("Invalid hdmx record size");
            reader.EnsureAvailable((long)count * size);
            if (count != 0 && size < numGlyphs + 2) return null;

            var records = new DeviceRecord[count];
            for (int i = 0; i < count; i++)
            {
                long next = reader.Position + size;
                var pixelSize = reader.ReadByte();
                if (i > 0 && pixelSize <= records[i - 1].PixelSize)
                    throw new InvalidDataException("Unordered hdmx records");
                records[i] = new()
                {
                    PixelSize = pixelSize,
                    MaxWidth = reader.ReadByte(),
                    Widths = reader.ReadBytes(numGlyphs),
                };
                reader.Seek(next);
            }
            return new() { Version = version, SizeDeviceRecord = size, Records = records };
        }

        public ushort Version { get; init; }
        public uint SizeDeviceRecord { get; init; }
        public IReadOnlyList<DeviceRecord> Records { get; init; } = [];

        public DeviceRecord? GetRecord(byte pixelSize)
        {
            foreach (var record in Records)
                if (record.PixelSize == pixelSize) return record;
            return null;
        }
    }

    public sealed class DeviceRecord
    {
        public byte PixelSize { get; init; }
        public byte MaxWidth { get; init; }
        public IReadOnlyList<byte> Widths { get; init; } = [];
    }
}

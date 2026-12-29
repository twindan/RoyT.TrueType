using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Avar
{
    /// <summary>
    /// Axis Variations Table
    /// </summary>
    public sealed class AvarTable
    {
        public static AvarTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            long end = (long)entry.Offset + entry.Length;
            if (entry.Length < 8 || end > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid avar table length");
            }

            reader.Seek(entry.Offset);
            var majorVersion = reader.ReadUInt16BigEndian();
            var minorVersion = reader.ReadUInt16BigEndian();
            if (majorVersion != 1)
            {
                return Empty;
            }

            reader.ReadUInt16BigEndian(); // Reserved
            var axisCount = reader.ReadUInt16BigEndian();
            var maps = new SegmentMap[axisCount];
            for (int i = 0; i < axisCount; i++)
            {
                maps[i] = SegmentMap.FromReader(reader, end);
            }

            return new() { MajorVersion = majorVersion, MinorVersion = minorVersion, AxisSegmentMaps = maps };
        }

        public static AvarTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<SegmentMap> AxisSegmentMaps { get; init; } = Array.Empty<SegmentMap>();
    }
}

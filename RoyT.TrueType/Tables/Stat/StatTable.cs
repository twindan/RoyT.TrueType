using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Stat
{
    /// <summary>
    /// Style Attributes Table
    /// </summary>
    public sealed class StatTable
    {
        public static StatTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            long start = entry.Offset;
            long end = start + entry.Length;
            if (entry.Length < 18 || end > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid STAT table length");
            }

            reader.Seek(start);
            var majorVersion = reader.ReadUInt16BigEndian();
            var minorVersion = reader.ReadUInt16BigEndian();
            if (majorVersion != 1)
            {
                return Empty;
            }

            int headerSize = minorVersion == 0 ? 18 : 20;
            var axisSize = reader.ReadUInt16BigEndian();
            var axisCount = reader.ReadUInt16BigEndian();
            var axesOffset = reader.ReadUInt32BigEndian();
            var valueCount = reader.ReadUInt16BigEndian();
            var offsetsOffset = reader.ReadUInt32BigEndian();
            if (entry.Length < headerSize ||
                (axisCount > 0 && (axisSize < 8 || axesOffset < headerSize ||
                    axesOffset + (long)axisCount * axisSize > entry.Length)) ||
                (valueCount > 0 && (axisCount == 0 || offsetsOffset < headerSize ||
                    (long)offsetsOffset + 2 * valueCount > entry.Length)))
            {
                throw new InvalidDataException("Invalid STAT record sizes or offsets");
            }

            ushort? fallbackNameId = minorVersion == 0 ? null : reader.ReadUInt16BigEndian();
            List<AxisRecord> axes = new(axisCount);
            for (int i = 0; i < axisCount; i++)
            {
                reader.Seek(start + axesOffset + (long)i * axisSize);
                axes.Add(AxisRecord.FromReader(reader));
            }

            // Each value offset is relative to the start of the offsets array.
            long offsetsStart = start + offsetsOffset;
            List<AxisValueTable> values = new(valueCount);
            for (int i = 0; i < valueCount; i++)
            {
                reader.Seek(offsetsStart + 2 * i);
                var offset = reader.ReadUInt16BigEndian();
                if (offset < 2 * valueCount || offsetsStart + offset + 2 > end)
                {
                    throw new InvalidDataException("Invalid STAT axis value offset");
                }

                reader.Seek(offsetsStart + offset);
                var value = AxisValueTable.FromReader(reader, axisCount, end);
                if (value != null)
                {
                    values.Add(value);
                }
            }

            return new()
            {
                MajorVersion = majorVersion,
                MinorVersion = minorVersion,
                ElidedFallbackNameId = fallbackNameId,
                DesignAxes = axes,
                AxisValues = values,
            };
        }

        public static StatTable Empty { get; } = new()
        {
            DesignAxes = Array.Empty<AxisRecord>(),
            AxisValues = Array.Empty<AxisValueTable>(),
        };

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public ushort? ElidedFallbackNameId { get; init; }
        public IReadOnlyList<AxisRecord> DesignAxes { get; init; }
        public IReadOnlyList<AxisValueTable> AxisValues { get; init; }
    }
}

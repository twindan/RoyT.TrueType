using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Mvar
{
    /// <summary>
    /// Metrics Variations Table
    /// </summary>
    public sealed class MvarTable
    {
        public static MvarTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            long start = entry.Offset;
            long end = start + entry.Length;
            if (entry.Length < 12 || end > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid MVAR table length");
            }

            reader.Seek(start);
            var majorVersion = reader.ReadUInt16BigEndian();
            var minorVersion = reader.ReadUInt16BigEndian();
            if (majorVersion != 1)
            {
                return Empty;
            }

            reader.ReadUInt16BigEndian(); // Reserved
            var recordSize = reader.ReadUInt16BigEndian();
            var count = reader.ReadUInt16BigEndian();
            var storeOffset = reader.ReadUInt16BigEndian();
            if (count > 0 && (recordSize < 8 || storeOffset < 12 + (long)count * recordSize || storeOffset >= entry.Length))
            {
                throw new InvalidDataException("Invalid MVAR record size or store offset");
            }

            List<ValueRecord> records = new(count);
            for (int i = 0; i < count; i++)
            {
                reader.Seek(start + 12 + i * recordSize);
                records.Add(ValueRecord.FromReader(reader));
            }

            return new()
            {
                MajorVersion = majorVersion,
                MinorVersion = minorVersion,
                ValueRecords = records,
                ItemVariationStore = count == 0 ? ItemVariationStore.Empty : ItemVariationStore.FromReader(reader, start + storeOffset, end),
            };
        }

        public static MvarTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<ValueRecord> ValueRecords { get; init; } = Array.Empty<ValueRecord>();
        public ItemVariationStore ItemVariationStore { get; init; } = ItemVariationStore.Empty;

        /// <summary>
        /// Returns the unrounded adjustment for a metric tag, or zero if the tag is absent.
        /// Coordinates must be normalized and in fvar axis order.
        /// </summary>
        public float GetDelta(string valueTag, IReadOnlyList<float> normalizedCoordinates)
        {
            foreach (var record in ValueRecords)
            {
                if (record.ValueTag == valueTag)
                {
                    return ItemVariationStore.GetDelta(record.DeltaSetIndex, normalizedCoordinates);
                }
            }

            return 0;
        }
    }
}

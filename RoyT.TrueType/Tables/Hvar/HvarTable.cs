using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System;
using System.IO;

namespace RoyT.TrueType.Tables.Hvar
{
    public sealed class HvarTable
    {
        public static HvarTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 1) throw new NotSupportedException($"Unsupported HVAR version {major}.{minor}");

            var store = reader.ReadUInt32BigEndian();
            var advance = reader.ReadUInt32BigEndian();
            var left = reader.ReadUInt32BigEndian();
            var right = reader.ReadUInt32BigEndian();
            if (store < 20) throw new InvalidDataException("Invalid HVAR store offset");

            long start = entry.Offset;
            return new()
            {
                MajorVersion = major,
                MinorVersion = minor,
                ItemVariationStore = ItemVariationStore.FromReader(reader, start + store, start + entry.Length),
                AdvanceWidthMapping = DeltaSetIndexMap.ReadMetricMap(reader, entry, advance, 20),
                LsbMapping = DeltaSetIndexMap.ReadMetricMap(reader, entry, left, 20),
                RsbMapping = DeltaSetIndexMap.ReadMetricMap(reader, entry, right, 20),
            };
        }

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public ItemVariationStore ItemVariationStore { get; init; } = ItemVariationStore.Empty;
        public DeltaSetIndexMap AdvanceWidthMapping { get; init; } = DeltaSetIndexMap.Empty;
        public DeltaSetIndexMap LsbMapping { get; init; } = DeltaSetIndexMap.Empty;
        public DeltaSetIndexMap RsbMapping { get; init; } = DeltaSetIndexMap.Empty;

        /// <summary>Only advance widths use implicit indices when the map is absent.</summary>
        public DeltaSetIndex GetAdvanceWidthIndex(ushort glyphId) =>
            AdvanceWidthMapping.Entries.Count == 0
                ? new DeltaSetIndex(0, glyphId)
                : AdvanceWidthMapping.GetIndex(glyphId);
    }
}

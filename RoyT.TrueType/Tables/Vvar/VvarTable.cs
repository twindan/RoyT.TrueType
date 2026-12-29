using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System.IO;

namespace RoyT.TrueType.Tables.Vvar
{
    /// <summary>
    /// Vertical Metrics Variations Table
    /// </summary>
    public sealed class VvarTable
    {
        public static VvarTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            long start = entry.Offset;
            long end = start + entry.Length;
            if (entry.Length < 24 || end > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid VVAR table length");
            }

            reader.Seek(start);
            var majorVersion = reader.ReadUInt16BigEndian();
            var minorVersion = reader.ReadUInt16BigEndian();
            if (majorVersion != 1)
            {
                return Empty;
            }

            var storeOffset = reader.ReadUInt32BigEndian();
            var advanceOffset = reader.ReadUInt32BigEndian();
            var topOffset = reader.ReadUInt32BigEndian();
            var bottomOffset = reader.ReadUInt32BigEndian();
            var originOffset = reader.ReadUInt32BigEndian();
            if (storeOffset < 24)
            {
                throw new InvalidDataException("Invalid VVAR store offset");
            }

            DeltaSetIndexMap ReadMap(uint offset)
            {
                if (offset == 0)
                {
                    return DeltaSetIndexMap.Empty;
                }

                if (offset < 24 || start + offset + 4 > end)
                {
                    throw new InvalidDataException("Invalid VVAR mapping offset");
                }

                reader.Seek(start + offset);
                return DeltaSetIndexMap.FromReader(reader, end);
            }

            return new()
            {
                MajorVersion = majorVersion,
                MinorVersion = minorVersion,
                ItemVariationStore = ItemVariationStore.FromReader(reader, start + storeOffset, end),
                AdvanceHeightMapping = ReadMap(advanceOffset),
                TsbMapping = ReadMap(topOffset),
                BsbMapping = ReadMap(bottomOffset),
                VOrgMapping = ReadMap(originOffset),
            };
        }

        public static VvarTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public ItemVariationStore ItemVariationStore { get; init; } = ItemVariationStore.Empty;
        public DeltaSetIndexMap AdvanceHeightMapping { get; init; } = DeltaSetIndexMap.Empty;
        public DeltaSetIndexMap TsbMapping { get; init; } = DeltaSetIndexMap.Empty;
        public DeltaSetIndexMap BsbMapping { get; init; } = DeltaSetIndexMap.Empty;
        public DeltaSetIndexMap VOrgMapping { get; init; } = DeltaSetIndexMap.Empty;

        /// <summary>
        /// Without an explicit advance height map, the glyph ID is the inner index of subtable zero.
        /// </summary>
        public DeltaSetIndex GetAdvanceHeightIndex(ushort glyphId) =>
            MajorVersion != 0 && AdvanceHeightMapping.Entries.Count == 0
                ? new DeltaSetIndex(0, glyphId)
                : AdvanceHeightMapping.GetIndex(glyphId);
    }
}

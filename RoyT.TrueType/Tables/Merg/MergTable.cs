using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Layout;
using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Merg
{
    public sealed class MergTable
    {
        /// <summary>Returns null when class definitions are out of glyph order.</summary>
        public static MergTable? FromReader(FontReader reader, TableRecordEntry entry)
            => LayoutReader.FromReader(reader, entry).ReadMerg();

        public ushort Version { get; init; }
        public ushort MergeClassCount { get; init; }
        public IReadOnlyList<ClassDefinition> ClassDefinitions { get; init; } = [];

        /// <summary>Rows and columns are the first and second classes in logical order.</summary>
        public IReadOnlyList<IReadOnlyList<MergeFlags>> MergeEntries { get; init; } = [];

        public ushort GetMergeClass(ushort glyphId)
        {
            foreach (var definition in ClassDefinitions)
            {
                var value = definition.GetClass(glyphId);
                if (value != 0) return value;
            }
            return 0;
        }

        public MergeFlags GetMergeFlags(ushort firstGlyphId, ushort secondGlyphId)
        {
            var first = GetMergeClass(firstGlyphId);
            var second = GetMergeClass(secondGlyphId);
            return first < MergeClassCount && second < MergeClassCount
                ? MergeEntries[first][second] : MergeFlags.None;
        }
    }

    [Flags]
    public enum MergeFlags : byte
    {
        None = 0,
        MergeLtr = 0x01,
        GroupLtr = 0x02,
        SecondIsSubordinateLtr = 0x04,
        MergeRtl = 0x10,
        GroupRtl = 0x20,
        SecondIsSubordinateRtl = 0x40,
    }
}

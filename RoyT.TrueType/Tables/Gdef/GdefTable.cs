using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Layout;
using RoyT.TrueType.Tables.Variations;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gdef
{
    public sealed class GdefTable
    {
        public static GdefTable FromReader(FontReader reader, TableRecordEntry entry)
            => FromReader(reader, entry, TrueTypeFontOpenFlags.None);

        internal static GdefTable FromReader(FontReader reader, TableRecordEntry entry, TrueTypeFontOpenFlags flags)
            => LayoutReader.FromReader(reader, entry, flags).ReadGdef();

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public ClassDefinition? GlyphClassDef { get; init; }
        public ClassDefinition? MarkAttachClassDef { get; init; }
        public CoverageTable? AttachCoverage { get; init; }
        public IReadOnlyList<IReadOnlyList<ushort>> AttachPoints { get; init; } = [];
        public CoverageTable? LigatureCoverage { get; init; }
        public IReadOnlyList<IReadOnlyList<CaretValue>> LigatureCarets { get; init; } = [];
        public IReadOnlyList<CoverageTable> MarkGlyphSets { get; init; } = [];
        public ItemVariationStore? ItemVariationStore { get; init; }

        public GlyphClass GetGlyphClass(ushort glyphId) => (GlyphClass)(GlyphClassDef?.GetClass(glyphId) ?? 0);
    }

    public enum GlyphClass : ushort { Unclassified, Base, Ligature, Mark, Component }

    public sealed record CaretValue(ushort Format, short? Coordinate, ushort? PointIndex, DeviceTable? Device);
}

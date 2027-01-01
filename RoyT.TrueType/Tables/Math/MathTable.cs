using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Layout;
using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Mathematics
{
    public sealed record MathTable(ushort MajorVersion, ushort MinorVersion, MathConstants Constants,
        MathGlyphInfo GlyphInfo, MathVariants Variants)
    {
        public static MathTable FromReader(FontReader reader, TableRecordEntry entry)
            => FromReader(reader, entry, TrueTypeFontOpenFlags.None);

        internal static MathTable FromReader(FontReader reader, TableRecordEntry entry, TrueTypeFontOpenFlags flags)
            => LayoutReader.FromReader(reader, entry, flags).ReadMath();
    }

    public sealed record MathValueRecord(short Value, DeviceTable? Device);

    /// <summary>One record per glyph in coverage order.</summary>
    public sealed record MathGlyphMap<T>(CoverageTable Coverage, IReadOnlyList<T> Records) where T : class
    {
        public T? GetByGlyph(ushort glyphId)
        {
            int index = Coverage.GetIndex(glyphId);
            return index < 0 ? null : Records[index];
        }
    }

    public sealed record MathGlyphInfo(
        MathGlyphMap<MathValueRecord>? ItalicsCorrectionInfo,
        MathGlyphMap<MathValueRecord>? TopAccentAttachment,
        CoverageTable? ExtendedShapeCoverage,
        MathGlyphMap<MathKernInfoRecord>? KernInfo);

    public sealed record MathKernInfoRecord(MathKern? TopRight, MathKern? TopLeft,
        MathKern? BottomRight, MathKern? BottomLeft);

    public sealed record MathKern(IReadOnlyList<MathValueRecord> CorrectionHeights,
        IReadOnlyList<MathValueRecord> KernValues);

    public sealed record MathVariants(ushort MinConnectorOverlap,
        MathGlyphMap<MathGlyphConstruction> Vertical, MathGlyphMap<MathGlyphConstruction> Horizontal);

    public sealed record MathGlyphConstruction(GlyphAssembly? Assembly, IReadOnlyList<MathGlyphVariantRecord> Variants);
    public sealed record MathGlyphVariantRecord(ushort VariantGlyph, ushort AdvanceMeasurement);
    public sealed record GlyphAssembly(MathValueRecord ItalicsCorrection, IReadOnlyList<GlyphPart> Parts);
    public sealed record GlyphPart(ushort GlyphId, ushort StartConnectorLength, ushort EndConnectorLength,
        ushort FullAdvance, GlyphPartFlags PartFlags);

    [Flags]
    public enum GlyphPartFlags : ushort
    {
        None = 0,
        Extender = 1 << 0,
    }
}

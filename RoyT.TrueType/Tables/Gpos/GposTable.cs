using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Layout;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gpos
{
    public sealed class GposTable
    {
        public static GposTable FromReader(FontReader reader, TableRecordEntry entry)
            => FromReader(reader, entry, TrueTypeFontOpenFlags.None);

        internal static GposTable FromReader(FontReader reader, TableRecordEntry entry, TrueTypeFontOpenFlags flags)
            => LayoutReader.FromReader(reader, entry, flags).ReadGpos();

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<ScriptRecord> Scripts { get; init; } = [];
        public IReadOnlyList<FeatureRecord> Features { get; init; } = [];
        public IReadOnlyList<PositioningLookup> Lookups { get; init; } = [];
        public IReadOnlyList<FeatureVariationRecord> FeatureVariations { get; init; } = [];
    }

    public sealed record PositioningLookup(ushort LookupType, ushort LookupFlag, ushort? MarkFilteringSet,
        IReadOnlyList<PositioningSubtable> Subtables);

    public abstract record PositioningSubtable(ushort Format, CoverageTable? Coverage);
    public sealed record UnsupportedPositioning(ushort Format) : PositioningSubtable(Format, null);
    public sealed record ExtensionPositioning(ushort ExtensionLookupType, PositioningSubtable Subtable)
        : PositioningSubtable(1, Subtable.Coverage);
    public sealed record ContextPositioning(ContextSubstitution Rules)
        : PositioningSubtable(Rules.Format, Rules.Coverage);

    public sealed record ValueRecord(short XPlacement, short YPlacement, short XAdvance, short YAdvance,
        DeviceTable? XPlacementDevice, DeviceTable? YPlacementDevice,
        DeviceTable? XAdvanceDevice, DeviceTable? YAdvanceDevice);

    public sealed record SingleAdjustment(ushort Format, CoverageTable Coverage, IReadOnlyList<ValueRecord?> Values)
        : PositioningSubtable(Format, Coverage);

    public sealed record PairValue(ushort SecondGlyph, ValueRecord? First, ValueRecord? Second);
    public sealed record PairAdjustment(ushort Format, CoverageTable Coverage) : PositioningSubtable(Format, Coverage)
    {
        public ClassDefinition? ClassDef1 { get; init; }
        public ClassDefinition? ClassDef2 { get; init; }
        /// <summary>Indexed by coverage for format 1, or by first glyph class for format 2.
        /// SecondGlyph holds the second class ID in format 2.</summary>
        public IReadOnlyList<IReadOnlyList<PairValue>> PairSets { get; init; } = [];

        public PairValue? GetPair(ushort first, ushort second)
        {
            int row = Coverage?.GetIndex(first) ?? -1;
            if (row < 0) return null;
            if (Format == 2)
            {
                row = ClassDef1?.GetClass(first) ?? 0;
                second = ClassDef2?.GetClass(second) ?? 0;
                return row < PairSets.Count && second < PairSets[row].Count ? PairSets[row][second] : null;
            }

            if (row < PairSets.Count)
                foreach (var pair in PairSets[row])
                    if (pair.SecondGlyph == second) return pair;
            return null;
        }
    }

    public sealed record Anchor(ushort Format, short X, short Y, ushort? PointIndex = null,
        DeviceTable? XDevice = null, DeviceTable? YDevice = null);
    public sealed record EntryExit(Anchor? Entry, Anchor? Exit);
    public sealed record CursivePositioning(CoverageTable Coverage, IReadOnlyList<EntryExit> Records)
        : PositioningSubtable(1, Coverage);

    public sealed record MarkRecord(ushort Class, Anchor Anchor);
    public sealed record AttachmentTarget(IReadOnlyList<IReadOnlyList<Anchor?>> Components);
    /// <summary>Targets follow target coverage order. Each component has one anchor per mark class.
    /// Bases and marks have a single component.</summary>
    public sealed record MarkPositioning(CoverageTable Coverage, CoverageTable TargetCoverage,
        ushort MarkClassCount, IReadOnlyList<MarkRecord> Marks, IReadOnlyList<AttachmentTarget> Targets)
        : PositioningSubtable(1, Coverage);
}

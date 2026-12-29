using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gsub
{
    public sealed class LookupTable
    {
        public ushort LookupType { get; init; }
        public ushort LookupFlag { get; init; }
        public ushort? MarkFilteringSet { get; init; }
        public IReadOnlyList<SubstitutionSubtable> Subtables { get; init; } = [];
    }

    public abstract class SubstitutionSubtable
    {
        public ushort Format { get; init; }
        public CoverageTable? Coverage { get; init; }
    }

    public sealed class UnsupportedSubstitution : SubstitutionSubtable { }

    public sealed class SingleSubstitution : SubstitutionSubtable
    {
        public short DeltaGlyphId { get; init; }
        public IReadOnlyList<ushort> SubstituteGlyphIds { get; init; } = [];

        public bool TrySubstitute(ushort glyphId, out ushort substitute)
        {
            int index = Coverage?.GetIndex(glyphId) ?? -1;
            if (index < 0)
            {
                substitute = glyphId;
                return false;
            }

            substitute = Format == 1 ? unchecked((ushort)(glyphId + DeltaGlyphId)) : SubstituteGlyphIds[index];
            return true;
        }
    }

    public sealed class MultipleSubstitution : SubstitutionSubtable
    {
        public IReadOnlyList<IReadOnlyList<ushort>> Sequences { get; init; } = [];
    }

    public sealed class AlternateSubstitution : SubstitutionSubtable
    {
        public IReadOnlyList<IReadOnlyList<ushort>> AlternateSets { get; init; } = [];
    }

    public sealed class LigatureSubstitution : SubstitutionSubtable
    {
        public IReadOnlyList<IReadOnlyList<Ligature>> LigatureSets { get; init; } = [];
    }

    public sealed class Ligature
    {
        public ushort LigatureGlyphId { get; init; }

        /// <summary>
        /// Remaining glyphs after the first component selected by coverage.
        /// </summary>
        public IReadOnlyList<ushort> ComponentGlyphIds { get; init; } = [];
    }

    public sealed class ExtensionSubstitution : SubstitutionSubtable
    {
        public ushort ExtensionLookupType { get; init; }
        public required SubstitutionSubtable Subtable { get; init; }
    }

    public sealed class ReverseChainingSubstitution : SubstitutionSubtable
    {
        public IReadOnlyList<CoverageTable> BacktrackCoverages { get; init; } = [];
        public IReadOnlyList<CoverageTable> LookaheadCoverages { get; init; } = [];
        public IReadOnlyList<ushort> SubstituteGlyphIds { get; init; } = [];
    }
}

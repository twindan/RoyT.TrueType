using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gsub
{
    /// <summary>
    /// Context and chained context substitutions. Formats 1 and 2 use rule sets.
    /// Format 3 uses coverage arrays and lookup records directly.
    /// </summary>
    public sealed class ContextSubstitution : SubstitutionSubtable
    {
        public ClassDefinition? BacktrackClassDef { get; init; }
        public ClassDefinition? InputClassDef { get; init; }
        public ClassDefinition? LookaheadClassDef { get; init; }
        public IReadOnlyList<IReadOnlyList<ContextRule>> RuleSets { get; init; } = Array.Empty<ContextRule[]>();
        public IReadOnlyList<CoverageTable> BacktrackCoverages { get; init; } = Array.Empty<CoverageTable>();
        public IReadOnlyList<CoverageTable> InputCoverages { get; init; } = Array.Empty<CoverageTable>();
        public IReadOnlyList<CoverageTable> LookaheadCoverages { get; init; } = Array.Empty<CoverageTable>();
        public IReadOnlyList<SequenceLookup> LookupRecords { get; init; } = Array.Empty<SequenceLookup>();
    }

    public sealed class ContextRule
    {
        public IReadOnlyList<ushort> BacktrackSequence { get; init; } = [];

        /// <summary>
        /// Glyph IDs (format 1) or class IDs (format 2) after the first input.
        /// </summary>
        public IReadOnlyList<ushort> InputSequence { get; init; } = [];
        public IReadOnlyList<ushort> LookaheadSequence { get; init; } = [];
        public IReadOnlyList<SequenceLookup> LookupRecords { get; init; } = [];
    }

    public readonly struct SequenceLookup
    {
        public ushort SequenceIndex { get; init; }
        public ushort LookupListIndex { get; init; }
    }
}

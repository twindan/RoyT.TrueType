using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gsub
{
    public sealed class CoverageTable
    {
        public ushort Format { get; init; }
        public int GlyphCount { get; init; }
        public IReadOnlyList<ushort> GlyphIds { get; init; } = Array.Empty<ushort>();
        public IReadOnlyList<GlyphRange> Ranges { get; init; } = Array.Empty<GlyphRange>();

        /// <summary>
        /// Returns the coverage index, or -1 for a glyph outside the coverage.
        /// </summary>
        public int GetIndex(ushort glyphId)
        {
            if (Format == 2)
            {
                var range = GlyphRange.Find(Ranges, glyphId);
                return range == null ? -1 : range.Value + glyphId - range.StartGlyphId;
            }

            int low = 0;
            int high = GlyphIds.Count - 1;
            while (low <= high)
            {
                int i = (low + high) / 2;
                if (GlyphIds[i] == glyphId)
                {
                    return i;
                }

                if (GlyphIds[i] < glyphId)
                    low = i + 1;
                else
                    high = i - 1;
            }

            return -1;
        }
    }

    public sealed class ClassDefinition
    {
        public ushort Format { get; init; }
        public ushort StartGlyphId { get; init; }
        public IReadOnlyList<ushort> ClassValues { get; init; } = Array.Empty<ushort>();
        public IReadOnlyList<GlyphRange> Ranges { get; init; } = Array.Empty<GlyphRange>();

        public ushort GetClass(ushort glyphId)
        {
            if (Format == 2)
            {
                return GlyphRange.Find(Ranges, glyphId)?.Value ?? 0;
            }

            int i = glyphId - StartGlyphId;
            return i >= 0 && i < ClassValues.Count ? ClassValues[i] : (ushort)0;
        }
    }

    public sealed class GlyphRange
    {
        public ushort StartGlyphId { get; init; }
        public ushort EndGlyphId { get; init; }

        /// <summary>
        /// Starting coverage index or class ID, according to the parent table.
        /// </summary>
        public ushort Value { get; init; }

        internal static GlyphRange? Find(IReadOnlyList<GlyphRange> ranges, ushort glyphId)
        {
            int low = 0;
            int high = ranges.Count - 1;
            while (low <= high)
            {
                int i = (low + high) / 2;
                var range = ranges[i];
                if (glyphId < range.StartGlyphId)
                    high = i - 1;
                else if (glyphId > range.EndGlyphId)
                    low = i + 1;
                else
                {
                    // Use the first coverage slot for a repeated boundary glyph.
                    while (i > 0 && ranges[i - 1].EndGlyphId == glyphId)
                        i--;
                    return ranges[i];
                }
            }

            return null;
        }
    }
}

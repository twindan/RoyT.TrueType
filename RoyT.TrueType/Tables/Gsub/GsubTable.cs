using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Layout;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Gsub
{
    /// <summary>
    /// Glyph Substitution Table. List ordering is significant for all index references.
    /// </summary>
    public sealed class GsubTable
    {
        public static GsubTable FromReader(FontReader reader, TableRecordEntry entry)
            => FromReader(reader, entry, TrueTypeFontOpenFlags.None);

        internal static GsubTable FromReader(FontReader reader, TableRecordEntry entry, TrueTypeFontOpenFlags flags)
        {
            if (entry.Length < 10 || entry.Length > int.MaxValue)
            {
                throw new InvalidDataException("Invalid GSUB table length");
            }

            return LayoutReader.FromReader(reader, entry, flags).ReadGsub();
        }

        public static GsubTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<ScriptRecord> Scripts { get; init; } = Array.Empty<ScriptRecord>();
        public IReadOnlyList<FeatureRecord> Features { get; init; } = Array.Empty<FeatureRecord>();
        public IReadOnlyList<LookupTable> Lookups { get; init; } = Array.Empty<LookupTable>();
        public IReadOnlyList<FeatureVariationRecord> FeatureVariations { get; init; } = Array.Empty<FeatureVariationRecord>();
    }
}

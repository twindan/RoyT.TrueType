using RoyT.TrueType.IO;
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
        {
            if (entry.Length < 10 || entry.Length > int.MaxValue || (long)entry.Offset + entry.Length > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid GSUB table length");
            }

            reader.Seek(entry.Offset);
            return new GsubReader(reader.ReadBytes((int)entry.Length)).ReadTable();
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

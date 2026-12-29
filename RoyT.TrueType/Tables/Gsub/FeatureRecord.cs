using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gsub
{
    public sealed class FeatureRecord
    {
        public string FeatureTag { get; init; } = string.Empty;
        public ushort FeatureParamsOffset { get; init; }
        public IReadOnlyList<ushort> LookupListIndices { get; init; } = [];
    }
}

using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gsub
{
    public sealed class FeatureVariationRecord
    {
        public IReadOnlyList<Condition> Conditions { get; init; } = [];
        public IReadOnlyList<FeatureSubstitution> Substitutions { get; init; } = [];
    }

    public sealed class Condition
    {
        public ushort Format { get; init; }
        public ushort AxisIndex { get; init; }
        public float FilterRangeMinValue { get; init; }
        public float FilterRangeMaxValue { get; init; }
    }

    public sealed class FeatureSubstitution
    {
        public ushort FeatureIndex { get; init; }
        public required FeatureRecord AlternateFeature { get; init; }
    }
}

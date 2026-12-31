using RoyT.TrueType.Tables.Variations;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Layout
{
    public sealed class DeviceTable
    {
        public ushort StartSize { get; init; }
        public ushort EndSize { get; init; }
        public IReadOnlyList<sbyte> Deltas { get; init; } = [];
        public DeltaSetIndex? VariationIndex { get; init; }
    }
}

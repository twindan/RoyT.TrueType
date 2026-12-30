using System;

namespace RoyT.TrueType.Tables.Cblc
{
    [Flags]
    public enum BitmapSizeFlags : sbyte
    {
        None = 0,
        HorizontalMetrics = 1 << 0,
        VerticalMetrics = 1 << 1,
    }
}

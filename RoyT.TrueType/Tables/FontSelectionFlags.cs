using System;

namespace RoyT.TrueType.Tables
{
    [Flags]
    public enum FontSelectionFlags : ushort
    {
        None = 0,
        Italic = 1 << 0,
        Underscore = 1 << 1,
        Negative = 1 << 2,
        Outlined = 1 << 3,
        Strikeout = 1 << 4,
        Bold = 1 << 5,
        Regular = 1 << 6,
        UseTypoMetrics = 1 << 7,
        Wws = 1 << 8,
        Oblique = 1 << 9,
    }
}

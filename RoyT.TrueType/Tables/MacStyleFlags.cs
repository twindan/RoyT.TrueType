using System;

namespace RoyT.TrueType.Tables
{
    [Flags]
    public enum MacStyleFlags : ushort
    {
        None = 0,
        Bold = 1 << 0,
        Italic = 1 << 1,
        Underline = 1 << 2,
        Outline = 1 << 3,
        Shadow = 1 << 4,
        Condensed = 1 << 5,
        Extended = 1 << 6,
    }
}

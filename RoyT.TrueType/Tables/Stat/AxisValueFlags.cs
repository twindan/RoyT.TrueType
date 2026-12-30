using System;

namespace RoyT.TrueType.Tables.Stat
{
    [Flags]
    public enum AxisValueFlags : ushort
    {
        None = 0,
        OlderSiblingFontAttribute = 1 << 0,
        ElidableAxisValueName = 1 << 1,
    }
}

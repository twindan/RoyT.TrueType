using System;

namespace RoyT.TrueType.Tables.Fvar
{
    [Flags]
    public enum VariationAxisFlags : ushort
    {
        None = 0,
        Hidden = 1 << 0,
    }
}

using System;

namespace RoyT.TrueType.Tables.Gvar
{
    [Flags]
    public enum GvarFlags : ushort
    {
        None = 0,
        LongOffsets = 1 << 0,
    }
}

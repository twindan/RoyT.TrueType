using System;

namespace RoyT.TrueType.Tables.Dsig
{
    [Flags]
    public enum DsigFlags : ushort
    {
        None = 0,
        CannotBeResigned = 1 << 0,
    }
}

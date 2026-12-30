using System;

namespace RoyT.TrueType.Tables.Cpal
{
    [Flags]
    public enum PaletteTypeFlags : uint
    {
        None = 0,
        UsableWithLightBackground = 1 << 0,
        UsableWithDarkBackground = 1 << 1,
    }
}

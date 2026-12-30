using System;

namespace RoyT.TrueType.Tables
{
    [Flags]
    public enum HeadFlags : ushort
    {
        None = 0,
        BaselineAtYZero = 1 << 0,
        LeftSideBearingAtXZero = 1 << 1,
        InstructionsDependOnPointSize = 1 << 2,
        ForceIntegerPpem = 1 << 3,
        InstructionsAlterAdvanceWidth = 1 << 4,
        Lossless = 1 << 11,
        Converted = 1 << 12,
        OptimizedForClearType = 1 << 13,
        LastResort = 1 << 14,
    }
}

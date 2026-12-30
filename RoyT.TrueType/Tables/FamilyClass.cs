namespace RoyT.TrueType.Tables
{
    /// <summary>
    /// IBM family class (high byte) and subclass (low byte) from the OS/2 table.
    /// A zero subclass indicates that only the family class is specified.
    /// </summary>
    public enum FamilyClass : short
    {
        None = 0,

        OldstyleSerif = 0x0100,
        OldstyleSerifIbmRoundedLegibility = 0x0101,
        OldstyleSerifGaralde = 0x0102,
        OldstyleSerifVenetian = 0x0103,
        OldstyleSerifModifiedVenetian = 0x0104,
        OldstyleSerifDutchModern = 0x0105,
        OldstyleSerifDutchTraditional = 0x0106,
        OldstyleSerifContemporary = 0x0107,
        OldstyleSerifCalligraphic = 0x0108,
        OldstyleSerifMiscellaneous = 0x010F,

        TransitionalSerif = 0x0200,
        TransitionalSerifDirectLine = 0x0201,
        TransitionalSerifScript = 0x0202,
        TransitionalSerifMiscellaneous = 0x020F,

        ModernSerif = 0x0300,
        ModernSerifItalian = 0x0301,
        ModernSerifScript = 0x0302,
        ModernSerifMiscellaneous = 0x030F,

        ClarendonSerif = 0x0400,
        ClarendonSerifClarendon = 0x0401,
        ClarendonSerifModern = 0x0402,
        ClarendonSerifTraditional = 0x0403,
        ClarendonSerifNewspaper = 0x0404,
        ClarendonSerifStubSerif = 0x0405,
        ClarendonSerifMonotone = 0x0406,
        ClarendonSerifTypewriter = 0x0407,
        ClarendonSerifMiscellaneous = 0x040F,

        SlabSerif = 0x0500,
        SlabSerifMonotone = 0x0501,
        SlabSerifHumanist = 0x0502,
        SlabSerifGeometric = 0x0503,
        SlabSerifSwiss = 0x0504,
        SlabSerifTypewriter = 0x0505,
        SlabSerifMiscellaneous = 0x050F,

        FreeformSerif = 0x0700,
        FreeformSerifModern = 0x0701,
        FreeformSerifMiscellaneous = 0x070F,

        SansSerif = 0x0800,
        SansSerifIbmNeoGrotesqueGothic = 0x0801,
        SansSerifHumanist = 0x0802,
        SansSerifLowXRoundGeometric = 0x0803,
        SansSerifHighXRoundGeometric = 0x0804,
        SansSerifNeoGrotesqueGothic = 0x0805,
        SansSerifModifiedNeoGrotesqueGothic = 0x0806,
        SansSerifTypewriterGothic = 0x0809,
        SansSerifMatrix = 0x080A,
        SansSerifMiscellaneous = 0x080F,

        Ornamental = 0x0900,
        OrnamentalEngraver = 0x0901,
        OrnamentalBlackLetter = 0x0902,
        OrnamentalDecorative = 0x0903,
        OrnamentalThreeDimensional = 0x0904,
        OrnamentalMiscellaneous = 0x090F,

        Script = 0x0A00,
        ScriptUncial = 0x0A01,
        ScriptBrushJoined = 0x0A02,
        ScriptFormalJoined = 0x0A03,
        ScriptMonotoneJoined = 0x0A04,
        ScriptCalligraphic = 0x0A05,
        ScriptBrushUnjoined = 0x0A06,
        ScriptFormalUnjoined = 0x0A07,
        ScriptMonotoneUnjoined = 0x0A08,
        ScriptMiscellaneous = 0x0A0F,

        Symbolic = 0x0C00,
        SymbolicMixedSerif = 0x0C03,
        SymbolicOldstyleSerif = 0x0C06,
        SymbolicNeoGrotesqueSansSerif = 0x0C07,
        SymbolicMiscellaneous = 0x0C0F,
    }
}

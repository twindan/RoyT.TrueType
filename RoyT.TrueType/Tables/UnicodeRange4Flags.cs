using System;

namespace RoyT.TrueType.Tables
{
    // OS/2 Unicode range bits 96–127, numbered locally within this word.
    [Flags]
    public enum UnicodeRange4Flags : uint
    {
        None = 0,
        Buginese = 1 << 0,
        Glagolitic = 1 << 1,
        Tifinagh = 1 << 2,
        YijingHexagramSymbols = 1 << 3,
        SylotiNagri = 1 << 4,
        LinearB = 1 << 5,
        AncientGreekNumbers = 1 << 6,
        Ugaritic = 1 << 7,
        OldPersian = 1 << 8,
        Shavian = 1 << 9,
        Osmanya = 1 << 10,
        CypriotSyllabary = 1 << 11,
        Kharoshthi = 1 << 12,
        TaiXuanJingSymbols = 1 << 13,
        Cuneiform = 1 << 14,
        CountingRodNumerals = 1 << 15,
        Sundanese = 1 << 16,
        Lepcha = 1 << 17,
        OlChiki = 1 << 18,
        Saurashtra = 1 << 19,
        KayahLi = 1 << 20,
        Rejang = 1 << 21,
        Cham = 1 << 22,
        AncientSymbols = 1 << 23,
        PhaistosDisc = 1 << 24,
        CarianLycianLydian = 1 << 25,
        DominoAndMahjongTiles = 1 << 26,
    }
}

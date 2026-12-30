using System;

namespace RoyT.TrueType.Tables
{
    // OS/2 Unicode range bits 64–95, numbered locally within this word.
    [Flags]
    public enum UnicodeRange3Flags : uint
    {
        None = 0,
        CombiningHalfMarks = 1 << 0,
        VerticalForms = 1 << 1,
        SmallFormVariants = 1 << 2,
        ArabicPresentationFormsB = 1 << 3,
        HalfwidthAndFullwidthForms = 1 << 4,
        Specials = 1 << 5,
        Tibetan = 1 << 6,
        Syriac = 1 << 7,
        Thaana = 1 << 8,
        Sinhala = 1 << 9,
        Myanmar = 1 << 10,
        Ethiopic = 1 << 11,
        Cherokee = 1 << 12,
        UnifiedCanadianAboriginalSyllabics = 1 << 13,
        Ogham = 1 << 14,
        Runic = 1 << 15,
        Khmer = 1 << 16,
        Mongolian = 1 << 17,
        BraillePatterns = 1 << 18,
        YiSyllables = 1 << 19,
        Tagalog = 1 << 20,
        OldItalic = 1 << 21,
        Gothic = 1 << 22,
        Deseret = 1 << 23,
        MusicalSymbols = 1 << 24,
        MathematicalAlphanumericSymbols = 1 << 25,
        PrivateUsePlanes15And16 = 1 << 26,
        VariationSelectors = 1 << 27,
        Tags = 1 << 28,
        Limbu = 1 << 29,
        TaiLe = 1 << 30,
        NewTaiLue = 1u << 31,
    }
}

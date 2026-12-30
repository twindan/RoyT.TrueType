using System;

namespace RoyT.TrueType.Tables
{
    // OS/2 Unicode range bits 0–31, numbered locally within this word.
    [Flags]
    public enum UnicodeRange1Flags : uint
    {
        None = 0,
        BasicLatin = 1 << 0,
        Latin1Supplement = 1 << 1,
        LatinExtendedA = 1 << 2,
        LatinExtendedB = 1 << 3,
        IpaExtensions = 1 << 4,
        SpacingModifierLetters = 1 << 5,
        CombiningDiacriticalMarks = 1 << 6,
        GreekAndCoptic = 1 << 7,
        Coptic = 1 << 8,
        Cyrillic = 1 << 9,
        Armenian = 1 << 10,
        Hebrew = 1 << 11,
        Vai = 1 << 12,
        Arabic = 1 << 13,
        NKo = 1 << 14,
        Devanagari = 1 << 15,
        Bangla = 1 << 16,
        Gurmukhi = 1 << 17,
        Gujarati = 1 << 18,
        Odia = 1 << 19,
        Tamil = 1 << 20,
        Telugu = 1 << 21,
        Kannada = 1 << 22,
        Malayalam = 1 << 23,
        Thai = 1 << 24,
        Lao = 1 << 25,
        Georgian = 1 << 26,
        Balinese = 1 << 27,
        HangulJamo = 1 << 28,
        LatinExtendedAdditional = 1 << 29,
        GreekExtended = 1 << 30,
        GeneralPunctuation = 1u << 31,
    }
}

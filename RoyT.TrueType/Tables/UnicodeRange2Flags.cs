using System;

namespace RoyT.TrueType.Tables
{
    // OS/2 Unicode range bits 32–63, numbered locally within this word.
    [Flags]
    public enum UnicodeRange2Flags : uint
    {
        None = 0,
        SuperscriptsAndSubscripts = 1 << 0,
        CurrencySymbols = 1 << 1,
        CombiningDiacriticalMarksForSymbols = 1 << 2,
        LetterlikeSymbols = 1 << 3,
        NumberForms = 1 << 4,
        Arrows = 1 << 5,
        MathematicalOperators = 1 << 6,
        MiscellaneousTechnical = 1 << 7,
        ControlPictures = 1 << 8,
        OpticalCharacterRecognition = 1 << 9,
        EnclosedAlphanumerics = 1 << 10,
        BoxDrawing = 1 << 11,
        BlockElements = 1 << 12,
        GeometricShapes = 1 << 13,
        MiscellaneousSymbols = 1 << 14,
        Dingbats = 1 << 15,
        CjkSymbolsAndPunctuation = 1 << 16,
        Hiragana = 1 << 17,
        Katakana = 1 << 18,
        Bopomofo = 1 << 19,
        HangulCompatibilityJamo = 1 << 20,
        PhagsPa = 1 << 21,
        EnclosedCjkLettersAndMonths = 1 << 22,
        CjkCompatibility = 1 << 23,
        HangulSyllables = 1 << 24,
        NonPlane0 = 1 << 25,
        Phoenician = 1 << 26,
        CjkUnifiedIdeographs = 1 << 27,
        PrivateUseAreaPlane0 = 1 << 28,
        CjkStrokes = 1 << 29,
        AlphabeticPresentationForms = 1 << 30,
        ArabicPresentationFormsA = 1u << 31,
    }
}

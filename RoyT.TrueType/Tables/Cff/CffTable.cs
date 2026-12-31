using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cff
{
    public sealed class CffTable
    {
        public static CffTable FromReader(FontReader reader, TableRecordEntry entry, ushort? glyphCount = null)
        {
            using var bounds = reader.EnterTable(entry);
            if (entry.Length > int.MaxValue) throw new InvalidDataException("CFF table too large");
            return new CffReader(reader.ReadBytes((int)entry.Length)).Read(glyphCount);
        }

        public byte MajorVersion { get; init; }
        public byte MinorVersion { get; init; }
        public byte HeaderSize { get; init; }
        public byte OffSize { get; init; }
        public string FontName { get; init; } = string.Empty;
        public CffFontDictionary TopDictionary { get; init; } = new();
        /// <summary>Custom strings, starting at SID 391.</summary>
        public IReadOnlyList<string> Strings { get; init; } = [];
        public IReadOnlyList<ArraySegment<byte>> GlobalSubroutines { get; init; } = [];
        /// <summary>Type 2 programs indexed by glyph ID.</summary>
        public IReadOnlyList<ArraySegment<byte>> CharStrings { get; init; } = [];
        /// <summary>Glyph ID to SID, or glyph ID to CID for CID-keyed fonts.</summary>
        public IReadOnlyList<ushort> Charset { get; init; } = [];
        /// <summary>Character code to glyph ID. Empty for CID-keyed fonts.</summary>
        public IReadOnlyList<ushort> Encoding { get; init; } = [];
        public bool IsCidKeyed => TopDictionary.Operators.ContainsKey(CffOperator.ROS);
        public IReadOnlyList<CffFontDictionary> FontDictionaries { get; init; } = [];
        public IReadOnlyList<byte> FDSelect { get; init; } = [];

        public string GetString(int sid)
        {
            var standard = CffStandardData.Strings;
            if (sid < 0 || sid >= standard.Length + Strings.Count)
                throw new ArgumentOutOfRangeException(nameof(sid));
            return sid < standard.Length ? standard[sid] : Strings[sid - standard.Length];
        }

        public string? GetGlyphName(int glyphId)
        {
            var id = Charset[glyphId];
            return IsCidKeyed ? null : GetString(id);
        }

        public CffFontDictionary GetFontDictionary(int glyphId)
        {
            if (glyphId < 0 || glyphId >= CharStrings.Count)
                throw new ArgumentOutOfRangeException(nameof(glyphId));
            return IsCidKeyed ? FontDictionaries[FDSelect[glyphId]] : TopDictionary;
        }
    }

    public sealed class CffFontDictionary
    {
        /// <summary>DICT operands in encoded order, including deltas for delta arrays.</summary>
        public IReadOnlyDictionary<CffOperator, IReadOnlyList<double>> Operators { get; init; }
            = new Dictionary<CffOperator, IReadOnlyList<double>>();
        public IReadOnlyDictionary<CffOperator, IReadOnlyList<double>> PrivateDictionary { get; init; }
            = new Dictionary<CffOperator, IReadOnlyList<double>>();
        public IReadOnlyList<ArraySegment<byte>> LocalSubroutines { get; init; } = [];
        /// <summary>CFF2 variation deltas for operands in the private dictionary.</summary>
        public IReadOnlyList<CffBlend> Blends { get; init; } = [];
    }

    public sealed record CffBlend(CffOperator Operator, int OperandIndex, int VsIndex, IReadOnlyList<double> Deltas);

    /// <summary>Top, Font and Private DICT operators. Escaped operators include the 0x0C prefix.</summary>
    public enum CffOperator : ushort
    {
        Version = 0, Notice = 1, FullName = 2, FamilyName = 3, Weight = 4, FontBBox = 5,
        BlueValues = 6, OtherBlues = 7, FamilyBlues = 8, FamilyOtherBlues = 9,
        StdHW = 10, StdVW = 11, UniqueId = 13, Xuid = 14, Charset = 15, Encoding = 16,
        CharStrings = 17, Private = 18, Subrs = 19, DefaultWidthX = 20, NominalWidthX = 21,
        VsIndex = 22, Blend = 23, VariationStore = 24,
        Copyright = 0x0C00, IsFixedPitch = 0x0C01, ItalicAngle = 0x0C02,
        UnderlinePosition = 0x0C03, UnderlineThickness = 0x0C04, PaintType = 0x0C05,
        CharStringType = 0x0C06, FontMatrix = 0x0C07, StrokeWidth = 0x0C08,
        BlueScale = 0x0C09, BlueShift = 0x0C0A, BlueFuzz = 0x0C0B, StemSnapH = 0x0C0C,
        StemSnapV = 0x0C0D, ForceBold = 0x0C0E, LanguageGroup = 0x0C11,
        ExpansionFactor = 0x0C12, InitialRandomSeed = 0x0C13, SyntheticBase = 0x0C14,
        PostScript = 0x0C15, BaseFontName = 0x0C16, BaseFontBlend = 0x0C17,
        ROS = 0x0C1E, CIDFontVersion = 0x0C1F, CIDFontRevision = 0x0C20,
        CIDFontType = 0x0C21, CIDCount = 0x0C22, UidBase = 0x0C23,
        FDArray = 0x0C24, FDSelect = 0x0C25, FontName = 0x0C26,
    }
}

using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables
{
    /// <summary>
    /// PostScript Table
    /// </summary>
    public sealed class PostTable
    {
        public static PostTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            long end = (long)entry.Offset + entry.Length;
            if (entry.Length < 32 || end > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid post table length");
            }

            reader.Seek(entry.Offset);
            // Version16Dot16 encodes version 2.5 as 0x00025000, unlike Fixed.
            var version = reader.ReadUInt32BigEndian() switch
            {
                0x00010000 => 1f,
                0x00020000 => 2f,
                0x00025000 => 2.5f,
                0x00030000 => 3f,
                _ => 0f,
            };
            if (version == 0)
            {
                return Empty;
            }

            return new()
            {
                Version = version,
                ItalicAngle = reader.ReadFixedBigEndian(),
                UnderlinePosition = reader.ReadInt16BigEndian(),
                UnderlineThickness = reader.ReadInt16BigEndian(),
                IsFixedPitch = reader.ReadUInt32BigEndian() != 0,
                MinMemType42 = reader.ReadUInt32BigEndian(),
                MaxMemType42 = reader.ReadUInt32BigEndian(),
                MinMemType1 = reader.ReadUInt32BigEndian(),
                MaxMemType1 = reader.ReadUInt32BigEndian(),
                GlyphNames = version switch
                {
                    1f => StandardNames,
                    2f => ReadIndexedNames(reader, end),
                    2.5f => ReadOffsetNames(reader, end),
                    _ => Array.Empty<string>(),
                },
            };
        }

        private static ushort ReadGlyphCount(FontReader reader, long end, int recordSize)
        {
            if (reader.Position + 2 > end)
            {
                throw new InvalidDataException("Missing post glyph count");
            }

            var count = reader.ReadUInt16BigEndian();
            if (reader.Position + count * recordSize > end)
            {
                throw new InvalidDataException("Truncated post glyph records");
            }

            return count;
        }

        private static string[] ReadIndexedNames(FontReader reader, long end)
        {
            var count = ReadGlyphCount(reader, end, 2);
            var indices = new ushort[count];
            int customCount = 0;
            for (int i = 0; i < count; i++)
            {
                indices[i] = reader.ReadUInt16BigEndian();
                customCount = Math.Max(customCount, indices[i] - StandardNames.Count + 1);
            }

            // Custom names may be shared or referenced out of order.
            var customNames = new string[customCount];
            for (int i = 0; i < customCount; i++)
            {
                if (reader.Position >= end)
                {
                    throw new InvalidDataException("Missing post glyph name");
                }

                var length = reader.ReadByte();
                if (reader.Position + length > end)
                {
                    throw new InvalidDataException("Truncated post glyph name");
                }

                customNames[i] = reader.ReadAscii(length);
            }

            var names = new string[count];
            for (int i = 0; i < count; i++)
            {
                var index = indices[i];
                names[i] = index < StandardNames.Count ? StandardNames[index] : customNames[index - StandardNames.Count];
            }

            return names;
        }

        private static string[] ReadOffsetNames(FontReader reader, long end)
        {
            var count = ReadGlyphCount(reader, end, 1);
            var names = new string[count];
            for (int i = 0; i < count; i++)
            {
                int index = i + reader.ReadSByte();
                if (index < 0 || index >= StandardNames.Count)
                {
                    throw new InvalidDataException("Invalid post glyph name offset");
                }

                names[i] = StandardNames[index];
            }

            return names;
        }

        public static PostTable Empty { get; } = new();

        public float Version { get; init; }
        public float ItalicAngle { get; init; }
        public short UnderlinePosition { get; init; }
        public short UnderlineThickness { get; init; }
        public bool IsFixedPitch { get; init; }
        public uint MinMemType42 { get; init; }
        public uint MaxMemType42 { get; init; }
        public uint MinMemType1 { get; init; }
        public uint MaxMemType1 { get; init; }

        /// <summary>
        /// PostScript names in glyph ID order. Empty for version 3.0 or an absent table.
        /// </summary>
        public IReadOnlyList<string> GlyphNames { get; init; } = Array.Empty<string>();

        // Macintosh standard glyph order, https://developer.apple.com/fonts/TrueType-Reference-Manual/RM06/Chap6post.html
        private static readonly IReadOnlyList<string> StandardNames = Array.AsReadOnly(new[]
        {
            ".notdef", ".null", "nonmarkingreturn", "space", "exclam", "quotedbl", "numbersign", "dollar",
            "percent", "ampersand", "quotesingle", "parenleft", "parenright", "asterisk", "plus", "comma",
            "hyphen", "period", "slash", "zero", "one", "two", "three", "four",
            "five", "six", "seven", "eight", "nine", "colon", "semicolon", "less",
            "equal", "greater", "question", "at", "A", "B", "C", "D",
            "E", "F", "G", "H", "I", "J", "K", "L",
            "M", "N", "O", "P", "Q", "R", "S", "T",
            "U", "V", "W", "X", "Y", "Z", "bracketleft", "backslash",
            "bracketright", "asciicircum", "underscore", "grave", "a", "b", "c", "d",
            "e", "f", "g", "h", "i", "j", "k", "l",
            "m", "n", "o", "p", "q", "r", "s", "t",
            "u", "v", "w", "x", "y", "z", "braceleft", "bar",
            "braceright", "asciitilde", "Adieresis", "Aring", "Ccedilla", "Eacute", "Ntilde", "Odieresis",
            "Udieresis", "aacute", "agrave", "acircumflex", "adieresis", "atilde", "aring", "ccedilla",
            "eacute", "egrave", "ecircumflex", "edieresis", "iacute", "igrave", "icircumflex", "idieresis",
            "ntilde", "oacute", "ograve", "ocircumflex", "odieresis", "otilde", "uacute", "ugrave",
            "ucircumflex", "udieresis", "dagger", "degree", "cent", "sterling", "section", "bullet",
            "paragraph", "germandbls", "registered", "copyright", "trademark", "acute", "dieresis", "notequal",
            "AE", "Oslash", "infinity", "plusminus", "lessequal", "greaterequal", "yen", "mu",
            "partialdiff", "summation", "product", "pi", "integral", "ordfeminine", "ordmasculine", "Omega",
            "ae", "oslash", "questiondown", "exclamdown", "logicalnot", "radical", "florin", "approxequal",
            "Delta", "guillemotleft", "guillemotright", "ellipsis", "nonbreakingspace", "Agrave", "Atilde", "Otilde",
            "OE", "oe", "endash", "emdash", "quotedblleft", "quotedblright", "quoteleft", "quoteright",
            "divide", "lozenge", "ydieresis", "Ydieresis", "fraction", "currency", "guilsinglleft", "guilsinglright",
            "fi", "fl", "daggerdbl", "periodcentered", "quotesinglbase", "quotedblbase", "perthousand", "Acircumflex",
            "Ecircumflex", "Aacute", "Edieresis", "Egrave", "Iacute", "Icircumflex", "Idieresis", "Igrave",
            "Oacute", "Ocircumflex", "apple", "Ograve", "Uacute", "Ucircumflex", "Ugrave", "dotlessi",
            "circumflex", "tilde", "macron", "breve", "dotaccent", "ring", "cedilla", "hungarumlaut",
            "ogonek", "caron", "Lslash", "lslash", "Scaron", "scaron", "Zcaron", "zcaron",
            "brokenbar", "Eth", "eth", "Yacute", "yacute", "Thorn", "thorn", "minus",
            "multiply", "onesuperior", "twosuperior", "threesuperior", "onehalf", "onequarter", "threequarters", "franc",
            "Gbreve", "gbreve", "Idotaccent", "Scedilla", "scedilla", "Cacute", "cacute", "Ccaron",
            "ccaron", "dcroat",
        });
    }
}

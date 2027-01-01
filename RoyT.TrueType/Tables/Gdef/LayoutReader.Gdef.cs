using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Gdef;
using System;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        internal GdefTable ReadGdef()
        {
            if (U16(0) != 1) throw new NotSupportedException("Unsupported GDEF version");
            var minor = U16(2);
            // SnowHut starts its glyph class definition immediately after the
            // ten-byte GDEF 1.0 header, in place of the mark attachment offset.
            bool shortHeader = minor == 0 && U16(4) == 10;
            if (shortHeader && Strict)
                throw new InvalidDataException("GDEF glyph class definition overlaps the header");
            int attach = U16(6), caret = U16(8);
            int sets = minor >= 2 ? U16(12) : 0;
            if (sets != 0 && U16(sets) != 1)
                throw new NotSupportedException("Unsupported GDEF mark glyph sets format");

            var attachCoverage = attach == 0 ? null : ReadCoverage(attach, attach);
            int attachCount = attach == 0 ? 0 : U16(attach + 2);
            if (attachCoverage != null && attachCoverage.GlyphCount != attachCount)
            {
                // Charis SIL 4.100 has coverage but no attachment records to look up.
                if (Strict || attachCount != 0)
                    throw new InvalidDataException("Invalid GDEF attachment count");
                attachCoverage = null;
            }

            return new()
            {
                MajorVersion = 1, MinorVersion = minor,
                GlyphClassDef = ReadClassDef(0, 4),
                MarkAttachClassDef = shortHeader ? null : ReadClassDef(0, 10),
                AttachCoverage = attachCoverage,
                AttachPoints = attachCount == 0 ? [] : ReadArray(attach + 4, attachCount, 2,
                    p => Values(Offset(attach, p))),
                LigatureCoverage = caret == 0 ? null : ReadCoverage(caret, caret),
                LigatureCarets = caret == 0 ? [] : ReadArray(caret + 4, U16(caret + 2), 2, p =>
                {
                    int glyph = Offset(caret, p);
                    return ReadArray(glyph + 2, U16(glyph), 2, q => ReadCaret(Offset(glyph, q)));
                }),
                MarkGlyphSets = sets == 0 ? [] : ReadArray(sets + 4, U16(sets + 2), 4, p => ReadCoverage(sets, p, true)),
                ItemVariationStore = minor >= 3 ? ReadStore(14) : null,
            };
        }

        private CaretValue ReadCaret(int p) => U16(p) switch
        {
            1 => new(1, I16(p + 2), null, null),
            2 => new(2, null, U16(p + 2), null),
            3 => new(3, I16(p + 2), null, Optional(p, p + 4, ReadDevice)),
            _ => throw new InvalidDataException("Invalid GDEF caret format"),
        };
    }
}

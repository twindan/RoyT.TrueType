using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cff;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cff2
{
    public sealed class Cff2Table
    {
        public static Cff2Table FromReader(FontReader reader, TableRecordEntry entry, ushort? glyphCount = null)
        {
            using var bounds = reader.EnterTable(entry);
            if (entry.Length > int.MaxValue) throw new InvalidDataException("CFF2 table too large");
            return new CffReader(reader.ReadBytes((int)entry.Length), cff2: true).ReadCff2(glyphCount);
        }

        public byte MajorVersion { get; init; }
        public byte MinorVersion { get; init; }
        public byte HeaderSize { get; init; }
        public ushort TopDictSize { get; init; }
        public required IReadOnlyDictionary<CffOperator, IReadOnlyList<double>> TopDictionary { get; init; }
        public IReadOnlyList<ArraySegment<byte>> GlobalSubroutines { get; init; } = [];
        /// <summary>Encoded glyph programs indexed by glyph ID, including empty programs.</summary>
        public IReadOnlyList<ArraySegment<byte>> CharStrings { get; init; } = [];
        public IReadOnlyList<CffFontDictionary> FontDictionaries { get; init; } = [];
        public IReadOnlyList<ushort> FDSelect { get; init; } = [];
        public ItemVariationStore? VariationStore { get; init; }

        public CffFontDictionary GetFontDictionary(int glyphId)
        {
            if (glyphId < 0 || glyphId >= CharStrings.Count)
                throw new ArgumentOutOfRangeException(nameof(glyphId));
            return FontDictionaries[FDSelect.Count == 0 ? 0 : FDSelect[glyphId]];
        }
    }
}

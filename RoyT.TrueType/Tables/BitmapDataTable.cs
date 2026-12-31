using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cblc;
using RoyT.TrueType.Tables.Cbdt;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RoyT.TrueType.Tables
{
    /// <summary>Glyph lookup shared by embedded and color bitmap data tables.</summary>
    public abstract class BitmapDataTable
    {
        private protected BitmapDataTable() { }

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<BitmapSize> Strikes { get; init; } = Array.Empty<BitmapSize>();
        private protected byte[] Data { get; init; } = [];

        /// <summary>
        /// Gets the first available bitmap for this glyph in strike order.
        /// </summary>
        public bool TryGetBitmap(uint glyphId, [NotNullWhen(true)] out GlyphBitmap? bitmap)
        {
            for (int i = 0; i < Strikes.Count; i++)
            {
                if (TryGetBitmap(glyphId, i, out bitmap))
                {
                    return true;
                }
            }

            bitmap = null;
            return false;
        }

        /// <summary>
        /// Gets a glyph bitmap from the specified zero-based strike.
        /// </summary>
        public bool TryGetBitmap(uint glyphId, int strikeIndex, [NotNullWhen(true)] out GlyphBitmap? bitmap)
        {
            bitmap = null;
            if (strikeIndex < 0 || strikeIndex >= Strikes.Count)
            {
                return false;
            }

            var strike = Strikes[strikeIndex];
            if (glyphId < strike.StartGlyphIndex || glyphId > strike.EndGlyphIndex)
            {
                return false;
            }

            foreach (var index in strike.IndexSubtables)
            {
                if (!index.TryGetLocation((ushort)glyphId, out long offset, out uint length))
                {
                    continue;
                }

                if (MajorVersion == 2 && index.ImageFormat is not (1 or 2 or 5 or 6 or 7 or 8 or 9))
                    return false;

                // Location offsets include the four-byte data table header.
                offset -= 4;
                if (offset < 0 || offset + length > Data.Length)
                {
                    throw new InvalidDataException("Bitmap outside bitmap data table");
                }

                using var reader = new FontReader(new MemoryStream(Data, (int)offset, (int)length, false));
                bitmap = GlyphBitmap.FromReader(reader, strike, index);
                return bitmap != null;
            }

            return false;
        }
    }
}

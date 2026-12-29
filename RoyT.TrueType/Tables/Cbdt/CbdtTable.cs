using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cblc;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RoyT.TrueType.Tables.Cbdt
{
    /// <summary>
    /// Color Bitmap Data Table
    /// </summary>
    public sealed class CbdtTable
    {
        public static CbdtTable FromReader(FontReader reader, TableRecordEntry entry, CblcTable locations)
        {
            if (entry.Length < 4 || entry.Length > int.MaxValue)
            {
                throw new InvalidDataException("Invalid CBDT table length");
            }

            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 3)
            {
                return Empty;
            }

            // Retain encoded images so lookups work after the font stream closes.
            return new()
            {
                MajorVersion = major,
                MinorVersion = minor,
                Strikes = locations.Strikes,
                Data = reader.ReadBytes((int)entry.Length - 4),
            };
        }

        public static CbdtTable Empty { get; } = new();
        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<BitmapSize> Strikes { get; init; } = Array.Empty<BitmapSize>();
        private byte[] Data { get; init; } = [];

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
        /// Gets a glyph bitmap from the specified zero-based CBLC strike.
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

                // CBLC offsets include the four-byte CBDT version header.
                offset -= 4;
                if (offset < 0 || offset + length > Data.Length)
                {
                    throw new InvalidDataException("Bitmap outside CBDT table");
                }

                using var reader = new FontReader(new MemoryStream(Data, (int)offset, (int)length, false));
                bitmap = GlyphBitmap.FromReader(reader, strike, index);
                return bitmap != null;
            }

            return false;
        }
    }
}

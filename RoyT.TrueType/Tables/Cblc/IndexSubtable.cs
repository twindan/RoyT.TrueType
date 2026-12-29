using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cbdt;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cblc
{
    public sealed class IndexSubtable
    {
        internal static IndexSubtable FromReader(FontReader reader, ushort first, ushort last, long end)
        {
            var format = reader.ReadUInt16BigEndian();
            var imageFormat = reader.ReadUInt16BigEndian();
            var dataOffset = reader.ReadUInt32BigEndian();
            int count = last - first + 1;
            uint imageSize = 0;
            BitmapGlyphMetrics? metrics = null;
            if (format == 2 || format == 5)
            {
                if (reader.Position + 12 > end)
                {
                    throw new InvalidDataException("Truncated CBLC shared metrics");
                }

                imageSize = reader.ReadUInt32BigEndian();
                metrics = BitmapGlyphMetrics.FromReader(reader, true);
            }

            bool sparse = format == 4 || format == 5;
            if (sparse)
            {
                if (reader.Position + 4 > end)
                {
                    throw new InvalidDataException("Missing CBLC sparse glyph count");
                }

                uint glyphCount = reader.ReadUInt32BigEndian();
                if (glyphCount > count)
                {
                    throw new InvalidDataException("Invalid CBLC sparse glyph count");
                }

                count = (int)glyphCount;
            }

            int bytes = format switch
            {
                1 or 4 => (count + 1) * 4,
                2 => 0,
                3 => (count + 1) * 2,
                5 => count * 2,
                _ => throw new InvalidDataException("Unsupported CBLC index format"),
            };
            if (reader.Position + bytes > end)
            {
                throw new InvalidDataException("Truncated CBLC bitmap index");
            }

            var glyphs = sparse ? new ushort[count] : Array.Empty<ushort>();
            var offsets = format is 1 or 3 or 4 ? new uint[count + 1] : Array.Empty<uint>();
            int recordCount = Math.Max(glyphs.Length, offsets.Length);
            for (int i = 0; i < recordCount; i++)
            {
                if (sparse)
                {
                    var glyph = reader.ReadUInt16BigEndian();
                    // Format 4 ends with a sentinel pair. Only its offset is used.
                    if (i < count)
                    {
                        if (glyph < first || glyph > last || (i > 0 && glyph <= glyphs[i - 1]))
                        {
                            throw new InvalidDataException("Invalid CBLC sparse glyph ID");
                        }

                        glyphs[i] = glyph;
                    }
                }

                if (offsets.Length > 0)
                {
                    offsets[i] = format == 1 ? reader.ReadUInt32BigEndian() : reader.ReadUInt16BigEndian();
                    if (i > 0 && offsets[i] < offsets[i - 1])
                    {
                        throw new InvalidDataException("Invalid CBLC bitmap offsets");
                    }
                }
            }

            return new()
            {
                FirstGlyphIndex = first,
                LastGlyphIndex = last,
                IndexFormat = format,
                ImageFormat = imageFormat,
                ImageDataOffset = dataOffset,
                ImageSize = imageSize,
                BigMetrics = metrics,
                SparseGlyphIds = glyphs,
                Offsets = offsets,
            };
        }

        public ushort FirstGlyphIndex { get; init; }
        public ushort LastGlyphIndex { get; init; }
        public ushort IndexFormat { get; init; }
        public ushort ImageFormat { get; init; }
        public uint ImageDataOffset { get; init; }
        public uint ImageSize { get; init; }
        public BitmapGlyphMetrics? BigMetrics { get; init; }
        private ushort[] SparseGlyphIds { get; init; } = Array.Empty<ushort>();

        /// <summary>
        /// Explicit IDs for sparse index formats 4 and 5. Other formats use the inclusive glyph range.
        /// </summary>
        public IReadOnlyList<ushort> GlyphIds => SparseGlyphIds;
        public IReadOnlyList<uint> Offsets { get; init; } = [];

        internal bool TryGetLocation(ushort glyphId, out long offset, out uint length)
        {
            offset = 0;
            length = 0;
            if (glyphId < FirstGlyphIndex || glyphId > LastGlyphIndex)
            {
                return false;
            }

            int index = glyphId - FirstGlyphIndex;
            if (IndexFormat == 4 || IndexFormat == 5)
            {
                index = Array.BinarySearch(SparseGlyphIds, glyphId);
                if (index < 0)
                {
                    return false;
                }
            }

            if (Offsets.Count == 0)
            {
                offset = ImageDataOffset + (long)index * ImageSize;
                length = ImageSize;
            }
            else
            {
                offset = (long)ImageDataOffset + Offsets[index];
                length = Offsets[index + 1] - Offsets[index];
            }

            return length != 0;
        }
    }
}

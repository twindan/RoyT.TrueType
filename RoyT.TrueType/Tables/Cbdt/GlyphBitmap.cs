using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cblc;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cbdt
{
    public sealed class GlyphBitmap
    {
        internal static GlyphBitmap? FromReader(FontReader reader, BitmapSize strike, IndexSubtable index)
        {
            long length = reader.BaseStream.Length;
            var format = index.ImageFormat;
            int metricsSize = format switch
            {
                1 or 2 or 8 or 17 => 5,
                6 or 7 or 9 or 18 => 8,
                5 or 19 => 0,
                _ => -1,
            };
            if (metricsSize < 0)
            {
                return null;
            }

            if (metricsSize > length)
            {
                throw new InvalidDataException("Missing bitmap glyph metrics");
            }

            var metrics = metricsSize == 0
                ? index.BigMetrics ?? throw new InvalidDataException("Missing bitmap glyph metrics")
                : BitmapGlyphMetrics.FromReader(reader, metricsSize == 8);
            if (format == 8 || format == 9)
            {
                // Format 8 has one padding byte following the small metrics.
                int countPosition = format == 8 ? 6 : 8;
                if (countPosition + 2 > length)
                {
                    throw new InvalidDataException("Missing bitmap component count");
                }

                reader.Seek(countPosition);
                var count = reader.ReadUInt16BigEndian();
                if (reader.Position + 4 * count > length)
                {
                    throw new InvalidDataException("Truncated bitmap components");
                }

                var components = new BitmapComponent[count];
                for (int i = 0; i < count; i++)
                {
                    components[i] = new()
                    {
                        GlyphId = reader.ReadUInt16BigEndian(),
                        OffsetX = reader.ReadSByte(),
                        OffsetY = reader.ReadSByte(),
                    };
                }

                return new() { Strike = strike, ImageFormat = format, Metrics = metrics, Components = components };
            }

            long byteCount;
            if (format is 17 or 18 or 19)
            {
                if (reader.Position + 4 > length)
                {
                    throw new InvalidDataException("Missing CBDT PNG length");
                }

                byteCount = reader.ReadUInt32BigEndian();
            }
            else
            {
                int rowBits = metrics.Width * strike.BitDepth;
                byteCount = format is 1 or 6
                    ? ((rowBits + 7) / 8) * metrics.Height
                    : (rowBits * metrics.Height + 7) / 8;
            }

            if (reader.Position + byteCount > length)
            {
                throw new InvalidDataException("Truncated bitmap image data");
            }

            return new()
            {
                Strike = strike,
                ImageFormat = format,
                Metrics = metrics,
                ImageData = reader.ReadBytes((int)byteCount),
            };
        }

        public required BitmapSize Strike { get; init; }
        public ushort ImageFormat { get; init; }
        public required BitmapGlyphMetrics Metrics { get; init; }
        public bool IsPng => ImageFormat is 17 or 18 or 19;

        /// <summary>
        /// Encoded PNG or packed bitmap bytes, excluding metrics and alignment padding.
        /// Composite glyphs provide component records instead.
        /// </summary>
        public byte[] ImageData { get; init; } = Array.Empty<byte>();
        public IReadOnlyList<BitmapComponent> Components { get; init; } = Array.Empty<BitmapComponent>();
    }

    public readonly struct BitmapComponent
    {
        public ushort GlyphId { get; init; }
        public sbyte OffsetX { get; init; }
        public sbyte OffsetY { get; init; }
    }
}

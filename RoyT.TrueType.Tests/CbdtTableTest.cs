using RoyT.TrueType.Helpers;
using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Cbdt;
using RoyT.TrueType.Tables.Cblc;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class CbdtTableTest
    {
        [Fact]
        public void ShouldReadNotoColorEmojiAfterClosingFontStream()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "NotoColorEmoji.ttf"));
            Assert.Equal(3, font.CblcTable.MajorVersion);
            Assert.Equal(3, font.CbdtTable.MajorVersion);
            var strike = Assert.Single(font.CblcTable.Strikes);
            Assert.Equal(109, strike.PpemX);
            Assert.Equal(109, strike.PpemY);
            Assert.Equal(32, strike.BitDepth);
            Assert.Equal(101, strike.Horizontal.Ascender);
            Assert.Equal(-27, strike.Horizontal.Descender);
            Assert.Equal(3, strike.IndexSubtables.Count);

            var glyph = GlyphHelper.GetGlyphIndex(0x1f600, font);
            Assert.Equal(882u, glyph);
            Assert.Equal(167u, GlyphHelper.GetGlyphIndex('❤', font));
            Assert.True(font.CbdtTable.TryGetBitmap(glyph, out var face));
            Assert.Equal(17, face.ImageFormat);
            Assert.Equal(136, face.Metrics.Width);
            Assert.Equal(128, face.Metrics.Height);
            Assert.Equal(101, face.Metrics.BearingY);
            Assert.Equal(136, face.Metrics.Advance);
            Assert.Equal(2176, face.ImageData.Length);
            Assert.False(font.CbdtTable.TryGetBitmap(18, out _));
            Assert.False(font.CbdtTable.TryGetBitmap(glyph, 1, out _));

            byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
            int count = 0;
            for (uint id = strike.StartGlyphIndex; id <= strike.EndGlyphIndex; id++)
            {
                if (font.CbdtTable.TryGetBitmap(id, 0, out var image))
                {
                    Assert.True(image.IsPng);
                    Assert.True(image.ImageData.AsSpan(0, 8).SequenceEqual(signature));
                    Assert.Equal(image.Metrics.Width, BinaryPrimitives.ReadInt32BigEndian(image.ImageData.AsSpan(16)));
                    Assert.Equal(image.Metrics.Height, BinaryPrimitives.ReadInt32BigEndian(image.ImageData.AsSpan(20)));
                    count++;
                }
            }

            Assert.Equal(3071, count);
        }

        [Fact]
        public void ShouldReturnEmptyTablesForFontsWithoutBitmaps()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "Hasklig-Medium.otf"));
            Assert.Same(CblcTable.Empty, font.CblcTable);
            Assert.Same(CbdtTable.Empty, font.CbdtTable);
            Assert.False(font.CbdtTable.TryGetBitmap(1, out _));
        }

        [Fact]
        public void ShouldReadBigMetricsAndSkipZeroLengthGlyphs()
        {
            var table = Parse(3, 18, new byte[] { 0, 0, 0, 0, 0, 0, 0, 16 },
                new byte[] { 1, 2, 0xff, 3, 4, 0xfe, 6, 7, 0, 0, 0, 3, 1, 2, 3, 0 });
            Assert.False(table.TryGetBitmap(10, out _));
            Assert.True(table.TryGetBitmap(12, out var bitmap));
            Assert.Equal(-1, bitmap.Metrics.BearingX);
            Assert.Equal((sbyte)-2, bitmap.Metrics.VertBearingX);
            Assert.Equal((byte)7, bitmap.Metrics.VertAdvance);
            Assert.Equal(new byte[] { 1, 2, 3 }, bitmap.ImageData);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(5)]
        public void ShouldUseSharedMetricsAndConstantSizeSlots(byte format)
        {
            byte[] shared = { 0, 0, 0, 6, 1, 2, 3, 4, 5, 6, 7, 8 };
            byte[] ids = { 0, 0, 0, 2, 0, 10, 0, 12 };
            byte[] slots = { 0, 0, 0, 1, 11, 0, 0, 0, 0, 1, 22, 0, 0, 0, 0, 1, 33, 0 };
            var table = Parse(format, 19, format == 2 ? shared : shared.Concat(ids).ToArray(), slots);
            Assert.Equal(format == 2, table.TryGetBitmap(11, out _));
            Assert.True(table.TryGetBitmap(12, out var bitmap));
            Assert.Same(table.Strikes[0].IndexSubtables[0].BigMetrics, bitmap.Metrics);
            Assert.Equal(format == 2 ? 33 : 22, Assert.Single(bitmap.ImageData));
        }

        [Fact]
        public void ShouldUseSparseOffsetsAndIgnoreSentinelGlyphId()
        {
            var table = Parse(4, 1, new byte[] { 0, 0, 0, 2, 0, 10, 0, 0, 0, 12, 0, 9, 0, 0, 0, 18 },
                new byte[] { 1, 1, 0, 0, 1, 1, 2, 3, 4, 1, 1, 0, 0, 1, 5, 6, 7, 8 });
            Assert.False(table.TryGetBitmap(11, out _));
            Assert.True(table.TryGetBitmap(12, out var bitmap));
            Assert.False(bitmap.IsPng);
            Assert.Equal(new byte[] { 5, 6, 7, 8 }, bitmap.ImageData);
        }

        [Fact]
        public void ShouldReadCompositeGlyphOffsetsAfterPadding()
        {
            var table = Parse(3, 8, new byte[] { 0, 0, 0, 12, 0, 12, 0, 12 },
                new byte[] { 1, 1, 0, 0, 1, 0, 0, 1, 0, 12, 0xff, 3 });
            Assert.True(table.TryGetBitmap(10, out var bitmap));
            var component = Assert.Single(bitmap.Components);
            Assert.Equal(12, component.GlyphId);
            Assert.Equal(-1, component.OffsetX);
            Assert.Equal(3, component.OffsetY);
            Assert.Empty(bitmap.ImageData);
        }

        [Fact]
        public void ShouldRespectSlotBoundsWhenReadingPng()
        {
            var table = Parse(3, 17, new byte[] { 0, 0, 0, 9, 0, 10, 0, 10 },
                new byte[] { 1, 1, 0, 0, 1, 0, 0, 0, 1, 0xff });
            Assert.Throws<InvalidDataException>(() => table.TryGetBitmap(10, out _));
        }

        [Fact]
        public void ShouldRejectTruncatedIndexAndDecreasingOffsets()
        {
            Assert.Throws<InvalidDataException>(() => Parse(1, 17, new byte[12], Array.Empty<byte>()));
            Assert.Throws<InvalidDataException>(() => Parse(3, 17, new byte[] { 0, 0, 0, 5, 0, 2, 0, 6 }, Array.Empty<byte>()));
        }

        private static CbdtTable Parse(byte indexFormat, byte imageFormat, byte[] index, byte[] images)
        {
            using var stream = new MemoryStream();
            stream.Write(new byte[]
            {
                // Directory entries followed by one strike covering glyphs 10 through 12.
                67, 66, 76, 67, 0, 0, 0, 0, 0, 0, 0, 32, 0, 0, 0, (byte)(72 + index.Length),
                67, 66, 68, 84, 0, 0, 0, 0, 0, 0, 0, (byte)(104 + index.Length), 0, 0, 0, (byte)(4 + images.Length),
                0, 3, 0, 0, 0, 0, 0, 1,
                0, 0, 0, 56, 0, 0, 0, (byte)(16 + index.Length), 0, 0, 0, 1, 0, 0, 0, 0
            });
            stream.Write(new byte[24]); // Horizontal and vertical line metrics
            stream.Write(new byte[]
            {
                0, 10, 0, 12, 16, 16, 32, 1,
                0, 10, 0, 12, 0, 0, 0, 8,
                0, indexFormat, 0, imageFormat, 0, 0, 0, 4
            });
            stream.Write(index);
            stream.Write(new byte[] { 0, 3, 0, 0 });
            stream.Write(images);
            stream.Position = 0;
            using var reader = new FontReader(stream);
            var locations = TableRecordEntry.FromReader(reader);
            var data = TableRecordEntry.FromReader(reader);
            return CbdtTable.FromReader(reader, data, CblcTable.FromReader(reader, locations));
        }
    }
}

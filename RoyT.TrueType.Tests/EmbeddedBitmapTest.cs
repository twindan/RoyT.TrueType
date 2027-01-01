using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Ebdt;
using RoyT.TrueType.Tables.Eblc;
using RoyT.TrueType.Tables.Ebsc;
using RoyT.TrueType.Tables.Sbix;
using System;
using System.IO;
using System.Text;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class EmbeddedBitmapTest
    {
        [Fact]
        public void ShouldReadFontLabPngsAfterClosingStream()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "TestFont-Regular-sbix.ttf"));
            var table = font.SbixTable!;
            Assert.Equal(1, table.Version);
            Assert.Equal(SbixFlags.Required, table.Flags);
            var strike = Assert.Single(table.Strikes);
            Assert.Equal(128, strike.Ppem);
            Assert.Equal(72, strike.Ppi);
            Assert.Equal(font.MaxpTable!.NumGlyphs + 1, strike.GlyphDataOffsets.Count);
            Assert.False(table.TryGetBitmap(3, out _));
            Assert.True(table.TryGetBitmap(4, out var a));
            Assert.Equal("png ", a.GraphicType);
            Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, a.ImageData[..8]);
            Assert.Equal(2305, a.ImageData.Length);
            Assert.True(table.TryGetBitmap(5, 0, out var b));
            Assert.Equal(2923, b.ImageData.Length);
            Assert.False(table.TryGetBitmap(6, out _));
        }

        [Fact]
        public void ShouldResolveDuplicatesWithTheirOwnOriginsAndRejectCycles()
        {
            byte[] data = [
                0, 1, 0, 3, 0, 0, 0, 1, 0, 0, 0, 12,
                0, 16, 0, 96, 0, 0, 0, 16, 0, 0, 0, 26, 0, 0, 0, 36,
                255, 254, 0, 3, .. "dupe"u8, 0, 1,
                0, 0, 0, 0, .. "jpg "u8, 255, 216
            ];
            using var reader = CreateReader("sbix", data);
            var table = SbixTable.FromReader(reader, TableRecordEntry.FromReader(reader), 2);
            Assert.True(table.Flags.HasFlag(SbixFlags.DrawOutlines));
            Assert.True(table.TryGetBitmap(0, out var duplicate));
            Assert.Equal((ushort)1, duplicate.DuplicateGlyphId);
            Assert.Equal(-2, duplicate.OriginOffsetX);
            Assert.Equal(3, duplicate.OriginOffsetY);
            Assert.Equal("jpg ", duplicate.GraphicType);
            Assert.Equal(new byte[] { 255, 216 }, duplicate.ImageData);

            data[37] = 0;
            using var cycle = CreateReader("sbix", data);
            table = SbixTable.FromReader(cycle, TableRecordEntry.FromReader(cycle), 2);
            Assert.Throws<InvalidDataException>(() => table.TryGetBitmap(0, out _));

            data[27] = 37;
            using var invalid = CreateReader("sbix", data);
            Assert.Throws<InvalidDataException>(() => SbixTable.FromReader(invalid, TableRecordEntry.FromReader(invalid), 2));
        }

        [Fact]
        public void ShouldReadFontToolsBitmapAndScale()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "Fake-Bitmap.ttf"));
            var strike = Assert.Single(font.EblcTable!.Strikes);
            Assert.Equal(1, strike.BitDepth);
            Assert.Equal(-2, strike.Horizontal.Descender);
            Assert.Equal(1, Assert.Single(strike.IndexSubtables).IndexFormat);
            Assert.False(font.EbdtTable!.TryGetBitmap(0, out _));
            Assert.True(font.EbdtTable.TryGetBitmap(1, out var bitmap));
            Assert.Same(strike, bitmap.Strike);
            Assert.Equal(1, bitmap.ImageFormat);
            Assert.Equal(2, bitmap.Metrics.Width);
            Assert.Equal(6, bitmap.Metrics.Height);
            Assert.Equal(4, bitmap.Metrics.Advance);
            Assert.Equal(new byte[] { 192, 192, 192, 192, 192, 192 }, bitmap.ImageData);

            var scale = font.EbscTable!.GetScale(16, 16)!;
            Assert.Equal(12, scale.Horizontal.Ascender);
            Assert.Equal(-4, scale.Horizontal.Descender);
            Assert.Equal(8, scale.SubstitutePpemX);
            Assert.Equal(strike.PpemY, scale.SubstitutePpemY);
            Assert.Null(font.EbscTable.GetScale(12, 12));
        }

        [Fact]
        public void ShouldIncludeLowerGlyphsAfterFirstStoredRangeUnlessStrict()
        {
            byte[] data = [
                0, 1, 0, 0, 0, 2, .. new byte[6],
                .. "EBLC"u8, .. new byte[7], 44, 0, 0, 0, 112,
                .. "EBDT"u8, .. new byte[7], 156, 0, 0, 0, 6,
                0, 2, 0, 0, 0, 0, 0, 1,
                0, 0, 0, 56, 0, 0, 0, 56, 0, 0, 0, 2, .. new byte[28],
                0, 4, 0, 4, 8, 8, 1, 1,
                0, 4, 0, 4, 0, 0, 0, 16,
                0, 0, 0, 0, 0, 0, 0, 36,
                0, 2, 0, 5, 0, 0, 0, 4, 0, 0, 0, 1, 2, 2, 0, 0, 2, 0, 0, 0,
                0, 2, 0, 5, 0, 0, 0, 5, 0, 0, 0, 1, 2, 2, 0, 0, 2, 0, 0, 0,
                0, 2, 0, 0, 0x80, 0xF0, 0, 0
            ];
            using var reader = new FontReader(new MemoryStream(data));
            var table = TrueTypeFont.FromStream(reader, "test").EbdtTable!;
            Assert.Equal(0, Assert.Single(table.Strikes).StartGlyphIndex);
            Assert.True(table.TryGetBitmap(0, out var glyph));
            Assert.Equal(0xF0, Assert.Single(glyph.ImageData));
            Assert.False(table.TryGetBitmap(3, out _));
            Assert.True(table.TryGetBitmap(4, out _));

            using var strict = new FontReader(new MemoryStream(data));
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(strict, "test", TrueTypeFontOpenFlags.Strict));
        }

        [Fact]
        public void ShouldUseFirstBitmapAtSharedEmbeddedBoundary()
        {
            byte[] data = [
                0, 2, 0, 0, 0, 0, 0, 1,
                0, 0, 0, 56, 0, 0, 0, 56, 0, 0, 0, 2, .. new byte[28],
                0, 1, 0, 3, 8, 8, 1, 1,
                0, 1, 0, 2, 0, 0, 0, 16,
                0, 2, 0, 3, 0, 0, 0, 36,
                0, 1, 0, 2, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 6, 0, 0, 0, 12,
                0, 1, 0, 2, 0, 0, 0, 16, 0, 0, 0, 0, 0, 0, 0, 6, 0, 0, 0, 12
            ];
            using var locations = CreateReader("EBLC", data);
            var eblc = EblcTable.FromReader(locations, TableRecordEntry.FromReader(locations));
            using var images = CreateReader("EBDT", [
                0, 2, 0, 0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 1, 2, 0,
                1, 1, 0, 1, 3, 0, 1, 1, 0, 1, 4, 0
            ]);
            var table = EbdtTable.FromReader(images, TableRecordEntry.FromReader(images), eblc);
            Assert.True(table.TryGetBitmap(2, out var shared));
            Assert.Equal(2, shared.Metrics.Advance);
            Assert.True(table.TryGetBitmap(3, out var next));
            Assert.Equal(4, next.Metrics.Advance);

            data[65] = 1; // Overlap both glyphs of the first range.
            using var invalid = CreateReader("EBLC", data);
            Assert.Throws<InvalidDataException>(() => EblcTable.FromReader(invalid, TableRecordEntry.FromReader(invalid)));
        }

        [Fact]
        public void ShouldReadSeparatedUnorderedIndexesAndEnforceBounds()
        {
            byte[] data = [
                0, 2, 0, 0, 0, 0, 0, 1,
                0, 0, 0, 56, 0, 0, 0, 40, 0, 0, 0, 2, .. new byte[28],
                0, 1, 0, 2, 8, 8, 1, 1,
                0, 2, 0, 2, 0, 0, 0, 32,
                0, 1, 0, 1, 0, 0, 0, 52, .. new byte[16],
                0, 2, 0, 5, 0, 0, 0, 5, 0, 0, 0, 1, 2, 2, 0, 0, 2, 0, 0, 0,
                0, 2, 0, 5, 0, 0, 0, 4, 0, 0, 0, 1, 2, 2, 0, 0, 2, 0, 0, 0
            ];
            using var locations = CreateReader("EBLC", data);
            var eblc = EblcTable.FromReader(locations, TableRecordEntry.FromReader(locations));
            using var images = CreateReader("EBDT", [0, 2, 0, 0, 0xF0]);
            var table = EbdtTable.FromReader(images, TableRecordEntry.FromReader(images), eblc);
            Assert.True(table.TryGetBitmap(1, out var glyph));
            Assert.Equal(0xF0, Assert.Single(glyph.ImageData));
            Assert.Throws<InvalidDataException>(() => table.TryGetBitmap(2, out _));
            using var truncated = CreateReader("EBLC", data[..^1]);
            Assert.Throws<InvalidDataException>(() => EblcTable.FromReader(truncated, TableRecordEntry.FromReader(truncated)));
            using var scale = CreateReader("EBSC", [0, 2, 0, 0, 0, 0, 0, 1, .. new byte[27]]);
            Assert.Throws<InvalidDataException>(() => EbscTable.FromReader(scale, TableRecordEntry.FromReader(scale)));
        }

        private static FontReader CreateReader(string tag, byte[] data)
        {
            byte[] bytes = [.. Encoding.ASCII.GetBytes(tag), .. new byte[7], 16, 0, 0, 0, (byte)data.Length, .. data, 0, 0];
            return new FontReader(new MemoryStream(bytes));
        }
    }
}

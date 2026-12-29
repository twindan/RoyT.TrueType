using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using System;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class PostTableTest
    {
        [Fact]
        public void ShouldReadGoogleSansPostScriptNames()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf");
            var font = TrueTypeFont.FromFile(path);
            var table = font.PostTable;

            Assert.Equal(2f, table.Version);
            Assert.Equal(0f, table.ItalicAngle);
            Assert.Equal(-160, table.UnderlinePosition);
            Assert.Equal(84, table.UnderlineThickness);
            Assert.False(table.IsFixedPitch);
            Assert.Equal(font.MaxpTable.NumGlyphs, table.GlyphNames.Count);
            Assert.Equal(".notdef", table.GlyphNames[0]);
            Assert.Equal("A", table.GlyphNames[1]);
            Assert.Equal("Aacute", table.GlyphNames[2]);
            Assert.Equal("Abreve", table.GlyphNames[3]);
            Assert.Equal("zero.small", table.GlyphNames[^1]);
        }

        [Fact]
        public void ShouldUseStandardGlyphOrderForVersionOne()
        {
            var table = Parse(0x00010000);
            Assert.Equal(258, table.GlyphNames.Count);
            Assert.Equal("A", table.GlyphNames[36]);
            Assert.Equal("dcroat", table.GlyphNames[257]);
        }

        [Fact]
        public void ShouldResolveSharedAndReorderedCustomNames()
        {
            var table = Parse(0x00020000, 0, 4, 1, 3, 1, 1, 1, 2, 1, 3, 2, 65, 66, 1, 67);
            Assert.Equal(new[] { "C", "dcroat", "AB", "C" }, table.GlyphNames);
        }

        [Fact]
        public void ShouldApplySignedOffsetsForVersionTwoPointFive()
        {
            var table = Parse(0x00025000, 0, 3, 36, 0xff, 1);
            Assert.Equal(2.5f, table.Version);
            Assert.Equal(new[] { "A", ".notdef", "space" }, table.GlyphNames);
        }

        [Fact]
        public void ShouldReadOnlyHeaderForVersionThree()
        {
            var table = Parse(0x00030000);
            Assert.Equal(3f, table.Version);
            Assert.Equal(-12.5f, table.ItalicAngle);
            Assert.True(table.IsFixedPitch);
            Assert.Equal(1u, table.MinMemType42);
            Assert.Equal(2u, table.MaxMemType42);
            Assert.Equal(3u, table.MinMemType1);
            Assert.Equal(4u, table.MaxMemType1);
            Assert.Empty(table.GlyphNames);
        }

        [Fact]
        public void ShouldRejectTruncatedNamesAndInvalidOffsets()
        {
            Assert.Throws<InvalidDataException>(() => Parse(0x00020000, 0, 1, 1, 2, 2, 65));
            Assert.Throws<InvalidDataException>(() => Parse(0x00025000, 0, 1, 0xff));
        }

        private static PostTable Parse(uint version, params byte[] data)
        {
            byte[] header =
            {
                0x70, 0x6f, 0x73, 0x74, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, (byte)(32 + data.Length),
                0, (byte)(version >> 16), (byte)(version >> 8), 0,
                0xff, 0xf3, 0x80, 0, 0xff, 0x60, 0, 84, 0, 0, 0, 2,
                0, 0, 0, 1, 0, 0, 0, 2, 0, 0, 0, 3, 0, 0, 0, 4
            };

            using var stream = new MemoryStream();
            stream.Write(header);
            stream.Write(data);
            stream.Position = 0;
            using var reader = new FontReader(stream);
            return PostTable.FromReader(reader, TableRecordEntry.FromReader(reader));
        }
    }
}

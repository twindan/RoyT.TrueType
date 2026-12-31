using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Cff;
using System;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class CffTableTest
    {
        [Fact]
        public void ShouldReadHaskligProgramsAndDictionaries()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "Hasklig-Medium.otf"));
            Assert.Null(font.GlyfTable);
            var table = font.CffTable!;
            Assert.Equal("Hasklig-Medium", table.FontName);
            Assert.Equal(font.MaxpTable!.NumGlyphs, table.CharStrings.Count);
            Assert.Equal(".notdef", table.GetGlyphName(0));
            Assert.Equal("A", table.GetGlyphName(2));
            Assert.Equal("uni029F", table.GetGlyphName(500));
            Assert.Equal(2, table.Encoding['A']);
            Assert.Equal(398, table.GlobalSubroutines.Count);
            var top = table.GetFontDictionary(0);
            Assert.Same(table.TopDictionary, top);
            Assert.Equal("Hasklig", table.GetString((int)top.Operators[CffOperator.FamilyName][0]));
            Assert.Equal(new double[] { -1136, -454, 797, 1060 }, top.Operators[CffOperator.FontBBox]);
            Assert.Equal(600, top.PrivateDictionary[CffOperator.DefaultWidthX][0]);
            Assert.Equal(0.0625, top.PrivateDictionary[CffOperator.BlueScale][0]);
            Assert.Equal(397, top.LocalSubroutines.Count);
            Assert.Equal(new byte[] { 0x8B, 0xCE, 0xF8, 0xA1 }, table.CharStrings[0].AsSpan(0, 4).ToArray());
        }

        [Fact]
        public void ShouldReadCustomCharsetAndSupplementalEncoding()
        {
            var table = Parse([
                1, 0, 4, 1, 0, 1, 1, 1, 2, 65,
                0, 1, 1, 1, 7, 164, 15, 168, 16, 176, 17,
                0, 0, 0, 0,
                1, 0, 34, 1,
                0x81, 1, 65, 1, 1, 97, 0, 34,
                0, 3, 1, 1, 2, 3, 4, 14, 14, 14
            ]);
            Assert.Equal("B", table.GetGlyphName(2));
            Assert.Equal(1, table.Encoding[65]);
            Assert.Equal(2, table.Encoding[66]);
            Assert.Equal(1, table.Encoding[97]);
        }

        [Fact]
        public void ShouldSelectCidFontDictionariesByRange()
        {
            var table = Parse([
                1, 0, 4, 1, 0, 1, 1, 1, 2, 65,
                0, 1, 1, 1, 16, 139, 139, 139, 12, 30, 173, 15, 178, 17, 188, 12, 36, 194, 12, 37,
                0, 0, 0, 0,
                2, 1, 244, 0, 1,
                0, 3, 1, 1, 2, 3, 4, 14, 14, 14,
                0, 2, 1, 1, 1, 1,
                3, 0, 2, 0, 0, 0, 0, 2, 1, 0, 3
            ]);
            Assert.True(table.IsCidKeyed);
            Assert.Equal(501, table.Charset[2]);
            Assert.Null(table.GetGlyphName(2));
            Assert.Same(table.FontDictionaries[0], table.GetFontDictionary(1));
            Assert.Same(table.FontDictionaries[1], table.GetFontDictionary(2));
        }

        [Fact]
        public void ShouldRejectInvalidIndexesAndMismatchedGlyphCounts()
        {
            Assert.Throws<InvalidDataException>(() => Parse([1, 0, 4, 1, 0, 1, 1, 0, 1]));
            Assert.Throws<InvalidDataException>(() => Parse([1, 0, 4, 1, 0, 1, 1, 1, 2]));
            Assert.Throws<InvalidDataException>(() => Parse([
                1, 0, 4, 1, 0, 1, 1, 1, 2, 65,
                0, 1, 1, 1, 3, 160, 17, 0, 0, 0, 0,
                0, 1, 1, 1, 2, 14
            ], 2));
        }

        private static CffTable Parse(byte[] payload, ushort? count = null)
        {
            byte[] bytes = [.. "CFF "u8, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, (byte)payload.Length, .. payload, 0, 0];
            using var reader = new FontReader(new MemoryStream(bytes));
            return CffTable.FromReader(reader, TableRecordEntry.FromReader(reader), count);
        }
    }
}

using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Cff;
using RoyT.TrueType.Tables.Cff2;
using System;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class Cff2TableTest
    {
        [Fact]
        public void ShouldReadFontToolsCff2AndPreserveEmptyCharStrings()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "FakeCFF2.otf"));
            Assert.Null(font.CffTable);
            var table = font.Cff2Table!;
            Assert.Equal(2, table.MajorVersion);
            Assert.Equal(5, table.HeaderSize);
            Assert.Equal(5, table.TopDictSize);
            Assert.Equal(14, Assert.Single(table.TopDictionary[CffOperator.CharStrings]));
            Assert.Equal(font.MaxpTable!.NumGlyphs, table.CharStrings.Count);
            Assert.Empty(table.CharStrings[0]);
            Assert.Equal(new byte[] { 247, 17, 22, 249, 130, 247, 142, 253, 130, 7 }, table.CharStrings[1]);
            Assert.Empty(table.GlobalSubroutines);
            Assert.Null(table.VariationStore);
            var dictionary = Assert.Single(table.FontDictionaries);
            Assert.Empty(dictionary.PrivateDictionary);
            Assert.Same(dictionary, table.GetFontDictionary(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => table.GetFontDictionary(2));
        }

        [Fact]
        public void ShouldReadWideDictionarySelectionAndCheckSentinel()
        {
            byte[] data = [
                2, 0, 5, 0, 8, 156, 17, 164, 12, 36, 178, 12, 37,
                0, 0, 0, 0,
                0, 0, 0, 2, 1, 1, 1, 1,
                0, 0, 0, 2, 1, 1, 4, 7, 139, 199, 18, 139, 199, 18,
                4, 0, 0, 0, 2, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 2
            ];
            var table = Parse(data, 2);
            Assert.Same(table.FontDictionaries[1], table.GetFontDictionary(0));
            Assert.Same(table.FontDictionaries[0], table.GetFontDictionary(1));
            Assert.Throws<InvalidDataException>(() => Parse(data, 3));
            data[^1] = 3;
            Assert.Throws<InvalidDataException>(() => Parse(data, 2));
        }

        [Fact]
        public void ShouldKeepPrivateBlendDeltasAndLocalSubroutines()
        {
            byte[] data = [
                2, 0, 5, 0, 7, 155, 17, 162, 12, 36, 189, 24,
                0, 0, 0, 0,
                0, 0, 0, 1, 1, 1, 1,
                0, 0, 0, 1, 1, 1, 4, 148, 172, 18,
                // vsindex 0, default 10, delta 2, one blend, StdHW, local subrs at +9.
                139, 22, 149, 141, 140, 23, 10, 148, 19,
                0, 0, 0, 1, 1, 1, 2, 11,
                // One axis, one region and one item variation data subtable.
                0, 30, 0, 1, 0, 0, 0, 12, 0, 1, 0, 0, 0, 22,
                0, 1, 0, 1, 0, 0, 64, 0, 64, 0,
                0, 0, 0, 0, 0, 1, 0, 0
            ];
            var table = Parse(data, 1);
            Assert.Equal(1, table.VariationStore!.AxisCount);
            var font = table.GetFontDictionary(0);
            Assert.Equal(11, Assert.Single(Assert.Single(font.LocalSubroutines)));
            Assert.Equal(10, Assert.Single(font.PrivateDictionary[CffOperator.StdHW]));
            var blend = Assert.Single(font.Blends);
            Assert.Equal(CffOperator.StdHW, blend.Operator);
            Assert.Equal(2, Assert.Single(blend.Deltas));
            Assert.Throws<InvalidDataException>(() => Parse(data[..^1], 1));
            data[33] = 140;
            Assert.Throws<InvalidDataException>(() => Parse(data, 1));
        }

        [Fact]
        public void ShouldRejectOversizedIndexBeforeAllocating()
        {
            Assert.Throws<InvalidDataException>(() => Parse([2, 0, 5, 0, 0, 255, 255, 255, 255, 1], 1));
        }

        private static Cff2Table Parse(byte[] data, ushort glyphCount)
        {
            byte[] bytes = [.. "CFF2"u8, .. new byte[7], 16, 0, 0, 0, (byte)data.Length, .. data, 0, 0];
            using var reader = new FontReader(new MemoryStream(bytes));
            return Cff2Table.FromReader(reader, TableRecordEntry.FromReader(reader), glyphCount);
        }
    }
}

using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Avar;
using RoyT.TrueType.Tables.Cvar;
using RoyT.TrueType.Tables.Gvar;
using System;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class TupleVariationsTest
    {
        private static TrueTypeFont GoogleSans() => TrueTypeFont.FromFile(
            Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf"));

        [Fact]
        public void ShouldNormalizeAndRemapGoogleSansCoordinates()
        {
            var font = GoogleSans();
            var maps = font.AvarTable.AxisSegmentMaps;
            Assert.Equal(3, maps.Count);
            Assert.Equal(4, maps[0].AxisValueMaps.Count);
            Assert.Equal(0x1fa3 / 16384f, maps[1].Map(0x1555 / 16384f));
            Assert.Equal(0x1fa3 / 32768f, maps[1].Map(0x1555 / 32768f));
            Assert.Equal(new float[3], font.NormalizeCoordinates(new[] { 18f, 400f, 0f }));
            Assert.Equal(new[] { -1f, 1f, -1f }, font.NormalizeCoordinates(new[] { 10f, 800f, -100f }));
            var normalized = font.NormalizeCoordinates(new[] { 17.5f, 500f, 0f });
            Assert.Equal(0x1fa3 / 16384f, normalized[1]);
            Assert.InRange(font.MvarTable.GetDelta("xhgt", normalized), 15f, 16f);
            Assert.Same(CvarTable.Empty, font.CvarTable);
        }

        [Fact]
        public void ShouldIgnoreSegmentMapMissingRequiredOrigin()
        {
            using var reader = CreateReader("avar", new byte[]
            {
                0, 1, 0, 0, 0, 0, 0, 1, 0, 3,
                0xc0, 0, 0xc0, 0, 0x10, 0, 0x20, 0, 0x40, 0, 0x40, 0
            });
            var table = AvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(0.25f, Assert.Single(table.AxisSegmentMaps).Map(0.25f));
        }

        [Fact]
        public void ShouldDecodeGoogleSansGlyphsAfterClosingFontStream()
        {
            var font = GoogleSans();
            var table = font.GvarTable;
            Assert.Equal(font.MaxpTable.NumGlyphs, table.GlyphCount);
            Assert.Equal(7, table.SharedTuples.Count);
            Assert.Equal(3, table.AxisCount);
            var glyph = table.GetGlyphVariations(0);
            Assert.Equal(5, glyph.Count);
            Assert.Equal(new[] { -1f, 0f, 0f }, glyph[0].PeakTuple);
            Assert.Equal(new[] { 5, 7 }, glyph[0].PointNumbers);
            Assert.Equal(new short[] { 4, -4 }, glyph[0].Deltas);
            Assert.Equal(new short[] { -3, 3 }, glyph[0].YDeltas);
            Assert.Empty(glyph[1].PointNumbers);
            Assert.Equal(new short[] { 3, 3, 7, 7, 3, 7, 7, 3, 0, 10, 0, 0 }, glyph[1].Deltas);
            Assert.Equal(new short[12], glyph[1].YDeltas);

            for (int i = 0; i < table.GlyphCount; i++)
            {
                foreach (var tuple in table.GetGlyphVariations(i))
                {
                    Assert.Equal(tuple.Deltas.Count, tuple.YDeltas.Count);
                    Assert.Equal(table.AxisCount, tuple.PeakTuple.Count);
                }
            }
        }

        [Fact]
        public void ShouldReadShortGlyphOffsetsAndAllPointDeltas()
        {
            using var reader = CreateReader("gvar", new byte[]
            {
                0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 26,
                0, 0, 0, 8, 0, 8,
                0, 1, 0, 10, 0, 5, 0xa0, 0, 0x40, 0,
                0, 1, 1, 0xff, 0x81, 0
            });
            var table = GvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            var tuple = Assert.Single(table.GetGlyphVariations(0));
            Assert.Empty(tuple.PointNumbers);
            Assert.Equal(new short[] { 1, -1 }, tuple.Deltas);
            Assert.Equal(new short[] { 0, 0 }, tuple.YDeltas);
            Assert.Empty(table.GetGlyphVariations(1));
        }

        [Fact]
        public void ShouldReadIntermediateRegionsAndSharedAndPrivateCvtIndices()
        {
            using var reader = CreateReader("cvar", new byte[]
            {
                0, 1, 0, 0, 0x80, 2, 0, 24,
                0, 6, 0xc0, 0, 0x20, 0, 0, 0, 0x40, 0,
                0, 2, 0xa0, 0, 0xc0, 0,
                3, 0, 1, 0x81, 1, 44, 0, 0,
                0, 0xfe, 0x80, 0x40, 1, 44,
                0, 0x82
            });
            var table = CvarTable.FromReader(reader, TableRecordEntry.FromReader(reader), 1);
            var tuple = table.Variations[0];
            Assert.Equal(0.5f, Assert.Single(tuple.PeakTuple));
            Assert.Equal(0f, Assert.Single(tuple.IntermediateStartTuple));
            Assert.Equal(1f, Assert.Single(tuple.IntermediateEndTuple));
            Assert.Equal(new[] { 1, 301, 301 }, tuple.PointNumbers);
            Assert.Equal(new short[] { -2, 0, 300 }, tuple.Deltas);
            Assert.Empty(tuple.YDeltas);
            Assert.Empty(table.Variations[1].PointNumbers);
            Assert.Equal(new short[3], table.Variations[1].Deltas);
        }

        [Fact]
        public void ShouldRejectTruncatedPackedDeltas()
        {
            using var reader = CreateReader("cvar", new byte[]
            {
                0, 1, 0, 0, 0, 1, 0, 14, 0, 2, 0xa0, 0, 0x40, 0, 0, 0x40
            });
            Assert.Throws<InvalidDataException>(() =>
                CvarTable.FromReader(reader, TableRecordEntry.FromReader(reader), 1));
        }

        private static FontReader CreateReader(string tag, byte[] data)
        {
            var stream = new MemoryStream();
            stream.Write(System.Text.Encoding.ASCII.GetBytes(tag));
            stream.Write(new byte[] { 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, checked((byte)data.Length) });
            stream.Write(data);
            stream.Position = 0;
            return new FontReader(stream);
        }
    }
}

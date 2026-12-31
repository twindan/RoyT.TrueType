using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Glyf;
using System;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class GlyfTableTest
    {
        [Fact]
        public void ShouldDecodeBungeeSpiceAfterClosingStream()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "BungeeSpice-Regular.ttf"));
            Assert.Null(font.CffTable);
            var table = font.GlyfTable!;
            Assert.Equal(font.MaxpTable!.NumGlyphs, table.GlyphCount);
            var glyph = table.GetGlyph(0);
            Assert.Equal(100, glyph.XMin);
            Assert.Equal(new ushort[] { 11, 15 }, glyph.EndPointsOfContours);
            Assert.Equal(16, glyph.Points.Count);
            Assert.Equal((864, -40), (glyph.Points[0].X, glyph.Points[0].Y));
            Assert.True(glyph.Points[0].OnCurve);
            Assert.False(glyph.Points[2].OnCurve);
            Assert.Equal((100, 724), (glyph.Points[4].X, glyph.Points[4].Y));
            Assert.Empty(table.GetGlyph(1).Points);
            var component = Assert.Single(table.GetGlyph(3).Components);
            Assert.Equal(2, component.GlyphIndex);
            Assert.True(component.Flags.HasFlag(GlyphComponentFlags.UseMyMetrics));

            for (int i = 0; i < table.GlyphCount; i++)
            {
                var outline = table.GetGlyph(i);
                if (outline.IsComposite) Assert.NotEmpty(outline.Components);
                else Assert.Equal(outline.NumberOfContours, outline.EndPointsOfContours.Count);
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => table.GetGlyph(table.GlyphCount));
        }

        [Fact]
        public void ShouldExpandRepeatedFlagsAndAccumulateBothAxes()
        {
            var glyph = Parse([
                0, 1, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 2, 0, 1, 0x22, 0x1F, 1, 0x31, 1, 2, 3, 4
            ]).GetGlyph(0);
            Assert.Equal(0x22, Assert.Single(glyph.Instructions));
            Assert.Equal((1, -3), (glyph.Points[0].X, glyph.Points[0].Y));
            Assert.Equal((3, -7), (glyph.Points[2].X, glyph.Points[2].Y));
        }

        [Fact]
        public void ShouldReadSignedOffsetsUnsignedPointIndicesAndTransforms()
        {
            var glyph = Parse([
                255, 255, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 0xA2, 0, 1, 250, 10, 0x40, 0, 0x20, 0, 0xE0, 0, 0x40, 0,
                1, 1, 0, 1, 255, 254, 0, 5,
                0, 2, 1, 2
            ], secondGlyph: true).GetGlyph(0);
            var first = glyph.Components[0];
            Assert.Equal((-6, 10), (first.Argument1, first.Argument2));
            Assert.Equal((1f, 0.5f, -0.5f, 1f), (first.XScale, first.Scale01, first.Scale10, first.YScale));
            Assert.Equal(65534, glyph.Components[1].Argument1);
            Assert.Equal(new byte[] { 1, 2 }, glyph.Instructions);
        }

        [Fact]
        public void ShouldRejectExcessiveRepeatsAndReadsPastGlyphEnd()
        {
            var table = Parse([0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x39, 1]);
            Assert.Throws<InvalidDataException>(() => table.GetGlyph(0));
            table = Parse([0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1], secondGlyph: true);
            Assert.Throws<InvalidDataException>(() => table.GetGlyph(0));
            Assert.Throws<InvalidDataException>(() => Parse([0], extraOffset: 1));
        }

        private static GlyfTable Parse(byte[] glyph, bool secondGlyph = false, uint extraOffset = 0)
        {
            uint end = (uint)glyph.Length;
            byte length = (byte)(end + (secondGlyph ? 10 : 0));
            byte[] bytes = [.. "glyf"u8, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, length, .. glyph, .. new byte[10]];
            using var reader = new FontReader(new MemoryStream(bytes));
            var loca = new LocaTable { Offsets = secondGlyph ? [0, end, length] : [0, end + extraOffset] };
            return GlyfTable.FromReader(reader, TableRecordEntry.FromReader(reader), loca);
        }
    }
}

using RoyT.TrueType.Helpers;
using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Colr;
using RoyT.TrueType.Tables.Cpal;
using RoyT.TrueType.Tables.Name;
using System;
using System.Buffers.Binary;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class CpalTableTest
    {
        [Fact]
        public void ShouldResolveBungeeSpiceGradientStopsAcrossPalettes()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "BungeeSpice-Regular.ttf"));
            var cpal = Assert.IsType<CpalTable>(font.CpalTable);
            Assert.Equal(0, cpal.Version);
            Assert.Equal(2, cpal.NumPaletteEntries);
            Assert.Equal(3, cpal.Palettes.Count);
            Assert.Equal(6, cpal.ColorRecords.Count);
            Assert.Same(cpal.Palettes[0], cpal.DefaultPalette);
            Assert.Equal(4, cpal.Palettes[2].FirstColorRecordIndex);

            var colr = Assert.IsType<ColrTable>(font.ColrTable);
            var glyphId = checked((ushort)GlyphHelper.GetGlyphIndex('A', font));
            var layers = Assert.IsType<PaintColrLayers>(colr.GetPaint(glyphId));
            Assert.Equal(2, layers.NumLayers);
            ColorStop FirstStop(int layer)
            {
                var glyph = Assert.IsType<PaintGlyph>(colr.LayerList[(int)layers.FirstLayerIndex + layer]);
                var gradient = Assert.IsType<PaintLinearGradient>(glyph.Paint);
                return gradient.ColorLine.ColorStops[0];
            }

            var outer = FirstStop(0);
            var inner = FirstStop(1);
            Assert.Equal(new ColorRecord(201, 9, 0, 255), cpal.DefaultPalette.GetColor(outer.PaletteIndex, outer.Alpha));
            Assert.Equal(new ColorRecord(255, 215, 0, 255), cpal.DefaultPalette.GetColor(inner.PaletteIndex, inner.Alpha));
            Assert.Equal(new ColorRecord(19, 42, 102, 255), cpal.Palettes[1].GetColor(outer.PaletteIndex));
            Assert.Equal(new ColorRecord(171, 254, 55, 255), cpal.Palettes[2].GetColor(inner.PaletteIndex));
        }

        [Fact]
        public void ShouldReadSharedRecordsAndVersionOneMetadata()
        {
            var table = Parse(VersionOne());
            Assert.Equal(1, table.Version);
            var first = table.DefaultPalette;
            var second = table.Palettes[1];
            Assert.Equal(PaletteTypeFlags.UsableWithLightBackground | PaletteTypeFlags.UsableWithDarkBackground, first.Type);
            Assert.Equal(PaletteTypeFlags.UsableWithDarkBackground, second.Type);
            Assert.Equal((NameId)256, first.LabelNameId);
            Assert.Null(second.LabelNameId);
            Assert.Null(table.PaletteEntryLabels[0]);
            Assert.Equal((NameId)257, table.PaletteEntryLabels[1]);
            Assert.Equal(new ColorRecord(30, 20, 10, 128), first.Colors[1]);
            Assert.Equal(first.Colors[1], second.Colors[0]);
            Assert.Equal(new ColorRecord(30, 20, 10, 64), second.GetColor(0, 0.5f));
        }

        [Fact]
        public void ShouldHandleAbsentMetadataAndCallerSuppliedForeground()
        {
            var bytes = VersionOne();
            Array.Clear(bytes, 16, 12);
            var table = Parse(bytes);
            var palette = table.DefaultPalette;
            Assert.Equal(PaletteTypeFlags.None, palette.Type);
            Assert.Null(palette.LabelNameId);
            Assert.All(table.PaletteEntryLabels, label => Assert.Null(label));
            Assert.Null(palette.GetColor(2));
            Assert.Null(palette.GetColor(ColrTable.ForegroundPaletteIndex));
            var foreground = new ColorRecord(10, 20, 30, 255);
            Assert.Equal(foreground with { Alpha = 128 }, palette.GetColor(ColrTable.ForegroundPaletteIndex, 0.5f, foreground));
        }

        [Theory]
        [InlineData(3, 0)]   // No entries
        [InlineData(5, 0)]   // No palettes
        [InlineData(15, 2)]  // Palette extends past the last color
        [InlineData(11, 0)]  // Missing required color array
        [InlineData(11, 45)] // Last color would cross the table boundary
        [InlineData(19, 12)] // Type array inside the header
        [InlineData(23, 54)] // Truncated palette labels
        [InlineData(27, 54)] // Truncated entry labels
        public void ShouldRejectInvalidCountsAndOffsets(int index, byte value)
        {
            var bytes = VersionOne();
            bytes[index] = value;
            Assert.Throws<InvalidDataException>(() => Parse(bytes));
        }

        private static byte[] VersionOne() =>
        [
            0, 1, 0, 2, 0, 2, 0, 3, 0, 0, 0, 44,
            0, 0, 0, 1, // Two palettes sharing the middle color
            0, 0, 0, 28, 0, 0, 0, 36, 0, 0, 0, 40,
            0, 0, 0, 3, 0, 0, 0, 2,
            1, 0, 255, 255, 255, 255, 1, 1,
            0, 0, 0, 255, 10, 20, 30, 128, 255, 255, 255, 255
        ];

        private static CpalTable Parse(byte[] table)
        {
            var bytes = new byte[28 + table.Length + 8];
            bytes[1] = 1;
            bytes[5] = 1;
            "CPAL"u8.CopyTo(bytes.AsSpan(12));
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20), 28);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(24), (uint)table.Length);
            table.CopyTo(bytes, 28);
            using var reader = new FontReader(new MemoryStream(bytes));
            return TrueTypeFont.FromStream(reader, "test").CpalTable!;
        }
    }
}

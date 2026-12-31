using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Mathematics;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class DeviceAndMathTablesTest
    {
        private static string FontPath(string name)
        {
            var system = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), name);
            if (File.Exists(system)) return system;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Windows", "Fonts", name);
        }

        private sealed class InstalledFontFactAttribute : FactAttribute
        {
            public InstalledFontFactAttribute(string name)
            {
                if (!File.Exists(FontPath(name))) Skip = $"{name} is not installed.";
            }
        }

        [Fact]
        public void ShouldReadWingdingsDeviceWidths()
        {
            var font = TrueTypeFont.FromFile(FontPath("wingding.ttf"));
            var table = font.HdmxTable!;
            Assert.Equal(0, table.Version);
            var record = table.GetRecord(11)!;
            Assert.Equal(font.MaxpTable!.NumGlyphs, record.Widths.Count);
            Assert.Equal(16, record.MaxWidth);
            Assert.Equal(6, record.Widths[0]);
        }

        [Fact]
        public void ShouldReadArialPrinterMetrics()
        {
            var table = TrueTypeFont.FromFile(FontPath("arial.ttf")).PcltTable!;
            Assert.Equal(1, table.MajorVersion);
            Assert.Contains("Arial", table.Typeface);
            Assert.Equal("ARLR00", table.FileName);
            Assert.Equal(8, table.CharacterComplement.Count);
            Assert.True(table.CapHeight > table.XHeight);
        }

        [InstalledFontFact("DejaVuSans.ttf")]
        public void ShouldReadDejaVuMathConstantsAndParenthesisAssembly()
        {
            var table = TrueTypeFont.FromFile(FontPath("DejaVuSans.ttf")).MathTable!;
            Assert.Equal(642, table.Constants.AxisHeight.Value);
            Assert.Equal(60, table.Constants.RadicalDegreeBottomRaisePercent);
            var construction = table.Variants.Vertical.GetByGlyph(11)!;
            Assert.Equal(3, construction.Assembly!.Parts.Count);
            Assert.Equal(GlyphPartFlags.Extender, construction.Assembly.Parts[1].PartFlags);
            Assert.NotEmpty(table.Variants.Horizontal.Records);
        }

        [InstalledFontFact("NotoSansJP-Black.otf")]
        public void ShouldReadNotoVerticalOrigins()
        {
            var table = TrueTypeFont.FromFile(FontPath("NotoSansJP-Black.otf")).VorgTable!;
            Assert.Equal(880, table.DefaultVertOriginY);
            Assert.Equal(880, table.GetVertOriginY(0));
            Assert.NotEmpty(table.VertOriginYMetrics);
            foreach (var metric in table.VertOriginYMetrics)
                Assert.Equal(metric.VertOriginY, table.GetVertOriginY(metric.GlyphIndex));
        }

        [Fact]
        public void ShouldRespectInclusiveGaspBoundaries()
        {
            using var reader = CreateReader("gasp", [0, 0, 0, 2, 0, 8, 0, 2, 255, 255, 0, 1]);
            var table = GaspTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(GaspBehavior.DoGray, table.GetBehavior(8));
            Assert.Equal(GaspBehavior.GridFit, table.GetBehavior(9));
        }

        [Fact]
        public void ShouldSkipDevicePaddingAndIgnoreStaleWidths()
        {
            byte[] data = [0, 0, 0, 2, 0, 0, 0, 4, 9, 8, 7, 0, 11, 10, 9, 0];
            using var reader = CreateReader("hdmx", data);
            var table = HdmxTable.FromReader(reader, TableRecordEntry.FromReader(reader), 1)!;
            Assert.Equal(9, Assert.Single(table.GetRecord(11)!.Widths));
            Assert.Null(table.GetRecord(10));
            reader.Seek(0);
            Assert.Null(HdmxTable.FromReader(reader, TableRecordEntry.FromReader(reader), 3));

            using var truncated = CreateReader("hdmx", data[..^1]);
            Assert.Throws<InvalidDataException>(() =>
                HdmxTable.FromReader(truncated, TableRecordEntry.FromReader(truncated), 1));
        }

        [Fact]
        public void ShouldReadSignedPrinterFieldsAndIgnoreUnsupportedVersions()
        {
            byte[] data = [0, 1, 0, 0, .. new byte[46], 254, 255, 64, 0];
            using var reader = CreateReader("PCLT", data);
            var table = PcltTable.FromReader(reader, TableRecordEntry.FromReader(reader))!;
            Assert.Equal(-2, table.StrokeWeight);
            Assert.Equal(-1, table.WidthType);
            data[1] = 2;
            using var unsupported = CreateReader("PCLT", data);
            Assert.Null(PcltTable.FromReader(unsupported, TableRecordEntry.FromReader(unsupported)));
        }

        [Fact]
        public void ShouldReadSignedOriginsAndRejectUnsortedOverrides()
        {
            byte[] data = [0, 1, 0, 0, 255, 254, 0, 2, 0, 2, 255, 255, 0, 9, 0, 6];
            using var reader = CreateReader("VORG", data);
            var table = VorgTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(-2, table.GetVertOriginY(3));
            Assert.Equal(-1, table.GetVertOriginY(2));
            Assert.Equal(6, table.GetVertOriginY(9));
            data[13] = 1;
            using var invalid = CreateReader("VORG", data);
            Assert.Throws<InvalidDataException>(() => VorgTable.FromReader(invalid, TableRecordEntry.FromReader(invalid)));
        }

        [Fact]
        public void ShouldResolveMathCoverageKernAndRelativeDeviceOffsets()
        {
            byte[] data = [
                0, 1, 0, 0, 0, 10, 0, 224, 1, 30, .. new byte[214],
                // Glyph info shares the same values and coverage for two adjustments.
                0, 8, 0, 8, 0, 16, 0, 22,
                0, 8, 0, 1, 255, 253, 0, 0,
                0, 1, 0, 1, 0, 7,
                // One top-right kern table, one boundary and two values.
                0, 12, 0, 1, 0, 18, 0, 0, 0, 0, 0, 0,
                0, 1, 0, 1, 0, 7,
                0, 1, 0, 50, 0, 0, 255, 252, 0, 14, 0, 6, 0, 0,
                0, 12, 0, 12, 0, 1, 0xC0, 0,
                // One horizontal construction with a single variant.
                0, 4, 0, 0, 0, 12, 0, 0, 0, 1, 0, 18,
                0, 1, 0, 1, 0, 7, 0, 0, 0, 1, 0, 8, 0, 99
            ];
            using var reader = CreateReader("MATH", data);
            var table = MathTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(-3, table.GlyphInfo.ItalicsCorrectionInfo!.GetByGlyph(7)!.Value);
            Assert.Null(table.GlyphInfo.TopAccentAttachment!.GetByGlyph(8));
            Assert.Equal(0, table.GlyphInfo.ExtendedShapeCoverage!.GetIndex(7));
            var kern = table.GlyphInfo.KernInfo!.GetByGlyph(7)!.TopRight!;
            Assert.Equal(50, Assert.Single(kern.CorrectionHeights).Value);
            Assert.Equal(-4, kern.KernValues[0].Value);
            Assert.Equal(-1, Assert.Single(kern.KernValues[0].Device!.Deltas));
            Assert.Equal(6, kern.KernValues[1].Value);
            var variant = Assert.Single(table.Variants.Horizontal.GetByGlyph(7)!.Variants);
            Assert.Equal(8, variant.VariantGlyph);
            Assert.Equal(99, variant.AdvanceMeasurement);

            data[235] = 2;
            using var invalid = CreateReader("MATH", data);
            Assert.Throws<InvalidDataException>(() => MathTable.FromReader(invalid, TableRecordEntry.FromReader(invalid)));
        }

        private static FontReader CreateReader(string tag, byte[] data)
        {
            byte[] bytes = [.. Encoding.ASCII.GetBytes(tag), .. new byte[7], 16, .. new byte[4], .. data, 0, 0];
            BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(12), data.Length);
            return new FontReader(new MemoryStream(bytes));
        }
    }
}

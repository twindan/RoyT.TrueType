using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Mvar;
using RoyT.TrueType.Tables.Hvar;
using RoyT.TrueType.Tables.Variations;
using RoyT.TrueType.Tables.Vvar;
using System;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class MetricVariationsTest
    {
        [Fact]
        public void ShouldReadGoogleSansAdvanceWidthVariation()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf");
            var font = TrueTypeFont.FromFile(path);
            var table = font.HvarTable!;
            var index = table.GetAdvanceWidthIndex(1);
            Assert.Equal(new DeltaSetIndex(6, 104), index);
            Assert.Equal(52f, table.ItemVariationStore.GetDelta(index, [0f, 1f, 0f]));
            Assert.True(table.LsbMapping.GetIndex(1).IsNone);
            Assert.True(table.RsbMapping.GetIndex(1).IsNone);
            var gasp = font.GaspTable!;
            Assert.Equal(1, gasp.Version);
            Assert.Equal(ushort.MaxValue, Assert.Single(gasp.Ranges).RangeMaxPpem);
            Assert.Equal(GaspBehavior.GridFit | GaspBehavior.DoGray | GaspBehavior.SymmetricGridFit |
                GaspBehavior.SymmetricSmoothing, gasp.GetBehavior(16));
        }

        [Fact]
        public void ShouldReadHorizontalBearingMapsAndImplicitAdvances()
        {
            byte[] header = [0, 1, 0, 0, 0, 0, 0, 20, 0, 0, 0, 0, 0, 0, 0, 84, 0, 0, 0, 89];
            using var reader = CreateReader("HVAR", header, VariationStore(), [0, 0, 0, 1, 1, 0, 0, 0, 1, 2]);
            var table = HvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(new DeltaSetIndex(0, 8), table.GetAdvanceWidthIndex(8));
            Assert.Equal(new DeltaSetIndex(0, 1), table.LsbMapping.GetIndex(8));
            Assert.Equal(new DeltaSetIndex(1, 0), table.RsbMapping.GetIndex(8));

            header[11] = 19;
            using var invalid = CreateReader("HVAR", header, VariationStore());
            Assert.Throws<InvalidDataException>(() => HvarTable.FromReader(invalid, TableRecordEntry.FromReader(invalid)));
        }

        [Fact]
        public void ShouldReadGoogleSansXHeightVariation()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf");
            var font = TrueTypeFont.FromFile(path);
            var table = font.MvarTable;
            var record = Assert.Single(table.ValueRecords);
            Assert.Equal("xhgt", record.ValueTag);
            Assert.Equal(new DeltaSetIndex(0, 0), record.DeltaSetIndex);
            Assert.Equal(3, table.ItemVariationStore.AxisCount);
            var region = Assert.Single(table.ItemVariationStore.Regions);
            Assert.Equal(-1f, region[0].PeakCoord);
            Assert.Equal(16f, table.GetDelta("xhgt", new[] { -1f, 0f, 0f }));
            Assert.Equal(8f, table.GetDelta("xhgt", new[] { -0.5f, 1f, 0f }));
            Assert.Equal(0f, table.GetDelta("xhgt", new float[3]));
            Assert.Equal(0f, table.GetDelta("unds", new float[3]));
            Assert.Null(font.VvarTable);
        }

        [Fact]
        public void ShouldHonorExtendedMetricRecordsAndNullDataOffsets()
        {
            using var reader = CreateReader("MVAR", new byte[]
            {
                0, 1, 0, 0, 0, 0, 0, 10, 0, 2, 0, 32,
                0x68, 0x61, 0x73, 0x63, 0, 0, 0, 0, 0, 0,
                0x78, 0x68, 0x67, 0x74, 0, 1, 0, 0, 0, 0
            }, VariationStore());
            var table = MvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(-300f, table.GetDelta("hasc", new[] { 1f }));
            Assert.Equal(-70000f, table.GetDelta("xhgt", new[] { 1f }));

            reader.Seek(16 + 32 + 12);
            reader.BaseStream.Write(new byte[4]);
            reader.Seek(0);
            var withNullOffset = MvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(0f, withNullOffset.GetDelta("xhgt", new[] { 1f }));
        }

        [Fact]
        public void ShouldReadAllVerticalMappingsAndReuseLastEntry()
        {
            using var reader = CreateReader("VVAR", new byte[]
            {
                0, 1, 0, 0, 0, 0, 0, 24, 0, 0, 0, 88, 0, 0, 0, 94,
                0, 0, 0, 100, 0, 0, 0, 107
            }, VariationStore(), new byte[]
            {
                0, 0, 0, 2, 1, 2,
                0, 0x18, 0, 1, 2, 0,
                0, 0x2f, 0, 1, 0, 0, 1,
                0, 0x3f, 0, 1, 0xff, 0xff, 0xff, 0xff
            });

            var table = VvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(new DeltaSetIndex(0, 1), table.GetAdvanceHeightIndex(0));
            Assert.Equal(new DeltaSetIndex(1, 0), table.GetAdvanceHeightIndex(25));
            Assert.Equal(new DeltaSetIndex(1, 0), table.TsbMapping.GetIndex(4));
            Assert.Equal(new DeltaSetIndex(0, 1), table.BsbMapping.GetIndex(4));
            Assert.True(table.VOrgMapping.GetIndex(4).IsNone);
            Assert.Equal(-150f, table.ItemVariationStore.GetDelta(table.TsbMapping.GetIndex(4), new[] { -0.5f }));
        }

        [Fact]
        public void ShouldUseImplicitIndicesOnlyForAdvanceHeight()
        {
            using var reader = CreateReader("VVAR", VerticalHeader(), VariationStore());
            var table = VvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            Assert.Equal(new DeltaSetIndex(0, 1), table.GetAdvanceHeightIndex(1));
            Assert.Equal(-5f, table.ItemVariationStore.GetDelta(table.GetAdvanceHeightIndex(1), new[] { -1f }));
            Assert.True(table.TsbMapping.GetIndex(1).IsNone);
            Assert.True(table.BsbMapping.GetIndex(1).IsNone);
            Assert.True(table.VOrgMapping.GetIndex(1).IsNone);
        }

        [Fact]
        public void ShouldRejectTruncatedDeltaSetsAndInvalidMapOffsets()
        {
            using var truncated = CreateReader("VVAR", VerticalHeader(), VariationStore()[..^1]);
            Assert.Throws<InvalidDataException>(() => VvarTable.FromReader(truncated, TableRecordEntry.FromReader(truncated)));

            var header = VerticalHeader();
            header[11] = 90;
            using var invalid = CreateReader("VVAR", header, VariationStore());
            Assert.Throws<InvalidDataException>(() => VvarTable.FromReader(invalid, TableRecordEntry.FromReader(invalid)));
        }

        private static byte[] VerticalHeader() => new byte[]
        {
            0, 1, 0, 0, 0, 0, 0, 24, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0
        };

        private static byte[] VariationStore() => new byte[]
        {
            0, 1, 0, 0, 0, 16, 0, 2, 0, 0, 0, 32, 0, 0, 0, 48,
            // One axis with positive and negative regions.
            0, 1, 0, 2, 0, 0, 0x40, 0, 0x40, 0, 0xc0, 0, 0xc0, 0, 0, 0,
            // Two rows with signed 16-bit and 8-bit deltas.
            0, 2, 0, 1, 0, 2, 0, 0, 0, 1, 0xfe, 0xd4, 2, 0, 4, 0xfb,
            // One row with signed 32-bit and 16-bit deltas.
            0, 1, 0x80, 1, 0, 2, 0, 0, 0, 1, 0xff, 0xfe, 0xee, 0x90, 0xfe, 0xd4
        };

        private static FontReader CreateReader(string tag, params byte[][] parts)
        {
            var stream = new MemoryStream();
            stream.Write(System.Text.Encoding.ASCII.GetBytes(tag));
            stream.Position = 16;
            foreach (var part in parts)
            {
                stream.Write(part);
            }

            stream.Position = 11;
            stream.WriteByte(16);
            stream.Position = 15;
            stream.WriteByte(checked((byte)(stream.Length - 16)));
            stream.Position = 0;
            return new FontReader(stream);
        }
    }
}

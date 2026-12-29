using System.IO;
using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Hmtx;
using RoyT.TrueType.Tables.Kern;
using RoyT.TrueType.Tables.Name;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class FontCompatibilityTest
    {
        [Theory]
        [InlineData(0, 0x80, 0x41, "\u00c4A")]
        [InlineData(1, 0x93, 0xfa, "\u65e5")]
        [InlineData(25, 0xd6, 0xd0, "\u4e2d")]
        [InlineData(32, 0xff, 0xff, "")]
        public void ShouldReadMacintoshNameAndRestorePosition(byte script, byte first, byte second, string expected)
        {
            using var reader = new FontReader(new MemoryStream(new byte[]
            {
                0, 1, 0, script, 0, 0, 0, 1, 0, 2, 0, 0, first, second
            }));

            var record = NameRecord.FromReader(reader, 12);
            Assert.Equal(expected, record.Text);
            Assert.Equal(12, reader.Position);
        }

        [Fact]
        public void ShouldReadOnlyDeclaredMetricsAndRejectMissingBearings()
        {
            using var reader = new FontReader(new MemoryStream(new byte[]
            {
                104, 109, 116, 120, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, 8,
                1, 0, 0, 2, 0, 3, 0, 4
            }));
            var entry = TableRecordEntry.FromReader(reader);
            var table = HmtxTable.FromReader(reader, entry, 1, 1);
            Assert.Equal(256, Assert.Single(table.HMetrics).AdvanceHeight);
            Assert.Empty(table.LeftSideBearings);
            Assert.Equal(20, reader.Position);
            Assert.Throws<InvalidDataException>(() => HmtxTable.FromReader(reader, entry, 2, 3));
            Assert.Throws<InvalidDataException>(() => HmtxTable.FromReader(reader, entry, 2, 1));
        }

        [Fact]
        public void ShouldKeepFirstAdjustmentForRepeatedKerningPair()
        {
            using var reader = new FontReader(new MemoryStream(new byte[]
            {
                0, 2, 0, 12, 0, 1, 0, 0,
                0, 3, 0, 4, 0xff, 0xfe,
                0, 3, 0, 4, 0, 8
            }));
            var table = Format0.FromReader(reader);
            Assert.Equal(2, table.Pairs);
            Assert.Single(table.Map);
            Assert.Equal(-2, table.Map[new KerningPair(3, 4)]);
        }
    }
}

using System;
using System.Globalization;
using System.IO;
using RoyT.TrueType.Helpers;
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
        [Fact]
        public void ShouldReturnNullForAbsentTables()
        {
            var bytes = new byte[12];
            bytes[1] = 1; // sfnt version 1.0, no table records
            using var reader = new FontReader(new MemoryStream(bytes));
            var font = TrueTypeFont.FromStream(reader, "empty");

            Assert.Empty(font.TableRecordEntries);
            Assert.Null(font.CmapTable);
            Assert.Null(font.ColrTable);
            Assert.Null(font.CpalTable);
            Assert.Null(font.NameTable);
            Assert.Null(font.HeadTable);
            Assert.Null(font.MaxpTable);
            Assert.Null(font.Os2Table);
            Assert.Null(font.KernTable);
            Assert.Null(font.FvarTable);
            Assert.Null(font.AvarTable);
            Assert.Null(font.GvarTable);
            Assert.Null(font.StatTable);
            Assert.Null(font.GsubTable);
            Assert.Null(font.GdefTable);
            Assert.Null(font.GposTable);
            Assert.Null(font.BaseTable);
            Assert.Null(font.LocaTable);
            Assert.Null(font.GlyfTable);
            Assert.Null(font.CffTable);
            Assert.Null(font.Cff2Table);
            Assert.Null(font.SbixTable);
            Assert.Null(font.EblcTable);
            Assert.Null(font.EbdtTable);
            Assert.Null(font.EbscTable);
            Assert.Null(font.JstfTable);
            Assert.Null(font.CvtTable);
            Assert.Null(font.FpgmTable);
            Assert.Null(font.MergTable);
            Assert.Null(font.MetaTable);
            Assert.Null(font.PrepTable);
            Assert.Null(font.VdmxTable);
            Assert.Null(font.DsigTable);
            Assert.Null(font.CollectionDsigTable);
            Assert.Null(font.LtshTable);
            Assert.Null(font.GaspTable);
            Assert.Null(font.HdmxTable);
            Assert.Null(font.HvarTable);
            Assert.Null(font.MathTable);
            Assert.Null(font.PcltTable);
            Assert.Null(font.VorgTable);
            Assert.Null(font.PostTable);
            Assert.Null(font.MvarTable);
            Assert.Null(font.HheaTable);
            Assert.Null(font.VheaTable);
            Assert.Null(font.HmtxTable);
            Assert.Null(font.VmtxTable);

            Assert.Equal(0u, GlyphHelper.GetGlyphIndex('A', font));
            Assert.Equal(0u, GlyphHelper.GetGlyphIndex(0x1F600, font));
            Assert.Equal(0f, KerningHelper.GetHorizontalKerning('A', 'V', font));
            Assert.Empty(NameHelper.GetName(NameId.FontSubfamilyName, CultureInfo.InvariantCulture, font));
            Assert.Empty(font.NormalizeCoordinates([]));
            Assert.Throws<ArgumentException>(() => font.NormalizeCoordinates([1f]));
        }

        [Fact]
        public void ShouldKeepDirectoryRecordsWhenCompanionTablesAreMissing()
        {
            var tags = new[] { "CBDT", "EBDT", "sbix", "cvar", "hmtx", "vmtx" };
            var bytes = new byte[12 + 16 * tags.Length];
            bytes[1] = 1;
            bytes[5] = (byte)tags.Length;
            for (int i = 0; i < tags.Length; i++)
            {
                System.Text.Encoding.ASCII.GetBytes(tags[i]).CopyTo(bytes, 12 + i * 16);
            }

            using var reader = new FontReader(new MemoryStream(bytes));
            var font = TrueTypeFont.FromStream(reader, "partial");

            Assert.All(tags, tag => Assert.True(font.TableRecordEntries.ContainsKey(tag)));
            Assert.Null(font.CbdtTable);
            Assert.Null(font.EbdtTable);
            Assert.Null(font.SbixTable);
            Assert.Null(font.CvarTable);
            Assert.Null(font.HmtxTable);
            Assert.Null(font.VmtxTable);
        }

        [Theory]
        [InlineData(0, 78, 66)]
        [InlineData(0, 66, 78)]
        [InlineData(0, 77, 78)]
        [InlineData(1, 85, 86)]
        [InlineData(4, 95, 96)]
        [InlineData(5, 99, 100)]
        public void ShouldRejectTruncatedOs2Table(byte version, byte declared, int available)
        {
            var bytes = new byte[16 + available];
            bytes[11] = 16;
            bytes[15] = declared;
            bytes[17] = version;
            using var reader = new FontReader(new MemoryStream(bytes));
            var entry = TableRecordEntry.FromReader(reader);

            Assert.Throws<InvalidDataException>(() => Os2Table.FromReader(reader, entry));
        }

        [Theory]
        [InlineData(68, 0)]
        [InlineData(78, 42)]
        public void ShouldReadBothVersionZeroOs2Layouts(byte declared, int descent)
        {
            const int offset = 16;
            var bytes = new byte[offset + 78];
            bytes[11] = offset;
            bytes[15] = declared;
            bytes[offset + 67] = 126;
            bytes[offset + 77] = 42;

            using var reader = new FontReader(new MemoryStream(bytes));
            var table = Os2Table.FromReader(reader, TableRecordEntry.FromReader(reader));

            Assert.Equal(126, table.UsLastCharIndex);
            Assert.Equal(descent, table.UsWinDescent);
            Assert.Equal(offset + declared, reader.Position);
        }

        [Theory]
        [InlineData(0, 4, 0x4e, 0x2d, "\u4e2d")]
        [InlineData(1, 0, 0x80, 0x41, "\u00c4A")]
        [InlineData(1, 1, 0x93, 0xfa, "\u65e5")]
        [InlineData(1, 2, 0xa4, 0xa4, "\u4e2d")]
        [InlineData(1, 3, 0xc7, 0xd1, "\ud55c")]
        [InlineData(1, 4, 0xc7, 0xc8, "\u0627\u0628")]
        [InlineData(1, 5, 0xe0, 0xe1, "\u05d0\u05d1")]
        [InlineData(1, 6, 0xa1, 0xa2, "\u0393\u0394")]
        [InlineData(1, 7, 0x80, 0x81, "\u0410\u0411")]
        [InlineData(1, 9, 0xb3, 0xda, "\u0915\u093e")]
        [InlineData(1, 9, 0xa1, 0xe9, "\u0950")]
        [InlineData(1, 10, 0xb3, 0xda, "\u0a15\u0a3e")]
        [InlineData(1, 10, 0xe8, 0xe9, "\u0a4d\u200d")]
        [InlineData(1, 11, 0xb3, 0xda, "\u0a95\u0abe")]
        [InlineData(1, 11, 0xa1, 0xe9, "\u0ad0")]
        [InlineData(1, 21, 0xa1, 0xa2, "\u0e01\u0e02")]
        [InlineData(1, 25, 0xd6, 0xd0, "\u4e2d")]
        [InlineData(1, 29, 0x81, 0xa2, "\u0100\u0118")]
        [InlineData(2, 0, 0x41, 0x42, "AB")]
        [InlineData(2, 1, 0x4e, 0x2d, "\u4e2d")]
        [InlineData(2, 2, 0xc5, 0xe9, "\u00c5\u00e9")]
        [InlineData(3, 0, 0x4e, 0x2d, "\u4e2d")]
        [InlineData(3, 1, 0x4e, 0x2d, "\u4e2d")]
        [InlineData(3, 2, 0x65, 0xe5, "\u65e5")]
        [InlineData(3, 3, 0xd6, 0xd0, "\u4e2d")]
        [InlineData(3, 4, 0xa4, 0xa4, "\u4e2d")]
        [InlineData(3, 5, 0xc7, 0xd1, "\ud55c")]
        [InlineData(3, 6, 0xd5, 0x5c, "\ud55c")]
        [InlineData(3, 10, 0x4e, 0x2d, "\u4e2d")]
        public void ShouldReadNameAndRestorePosition(byte platform, byte encoding, byte first, byte second, string expected)
        {
            using var reader = new FontReader(new MemoryStream(new byte[]
            {
                0, platform, 0, encoding, 0, 0, 0, 1, 0, 2, 0, 0, first, second
            }));

            var record = NameRecord.FromReader(reader, 12);
            Assert.Equal(expected, record.Text);
            Assert.Equal(12, reader.Position);
        }

        [Theory]
        [InlineData(0, 5)]
        [InlineData(1, 8)]
        [InlineData(1, 12)]
        [InlineData(1, 32)]
        [InlineData(2, 3)]
        [InlineData(3, 7)]
        [InlineData(3, 8)]
        [InlineData(3, 9)]
        [InlineData(3, 11)]
        [InlineData(99, 0)]
        public void ShouldRejectUnsupportedNameEncoding(byte platform, byte encoding)
        {
            using var reader = new FontReader(new MemoryStream(new byte[]
            {
                0, platform, 0, encoding, 0, 0, 0, 1, 0, 2, 0, 0, 0, 65
            }));

            Assert.Throws<NotSupportedException>(() => NameRecord.FromReader(reader, 12));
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

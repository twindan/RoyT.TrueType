using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Dsig;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class SignatureAndThresholdTest
    {
        [Fact]
        public void ShouldReadInstalledWingdings()
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "wingding.ttf");
            var font = TrueTypeFont.FromFile(path);
            var bytes = File.ReadAllBytes(path);
            var ltsh = font.LtshTable!;
            Assert.Equal(0, ltsh.Version);
            Assert.Equal(font.MaxpTable!.NumGlyphs, ltsh.NumGlyphs);
            int thresholds = (int)font.TableRecordEntries["LTSH"].Offset + 4;
            Assert.Equal(bytes.AsSpan(thresholds, ltsh.NumGlyphs).ToArray(), ltsh.YPixels);

            var dsig = font.DsigTable!;
            Assert.Equal(1u, dsig.Version);
            Assert.True(dsig.Flags.HasFlag(DsigFlags.CannotBeResigned));
            var record = Assert.Single(dsig.SignatureRecords);
            Assert.Equal(1u, record.Format);
            int block = (int)(font.TableRecordEntries["DSIG"].Offset + record.SignatureBlockOffset);
            int size = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(block + 4));
            Assert.True(size > 0);
            Assert.Equal(bytes.AsSpan(block + 8, size).ToArray(), record.Signature);
            Assert.Null(font.CollectionDsigTable);
        }

        [Fact]
        public void ShouldKeepEmptySignatureTableDistinctFromAbsentTable()
        {
            var table = Parse("DSIG", [0, 0, 0, 1, 0, 0, 0, 0]).DsigTable!;
            Assert.Equal(DsigFlags.None, table.Flags);
            Assert.Empty(table.SignatureRecords);
        }

        [Fact]
        public void ShouldFollowBlockOffsetsAndPreserveUnknownFormats()
        {
            var table = Parse("DSIG", [
                0, 0, 0, 1, 0, 2, 0, 1,
                0, 0, 0, 1, 0, 0, 0, 11, 0, 0, 0, 36,
                0, 0, 0, 9, 0, 0, 0, 3, 0, 0, 0, 32,
                1, 2, 3, 0,
                0, 0, 0, 0, 0, 0, 0, 3, 4, 5, 6, 0
            ]).DsigTable!;
            Assert.Equal(new byte[] { 4, 5, 6 }, table.SignatureRecords[0].Signature);
            Assert.Equal(new byte[] { 1, 2, 3 }, table.SignatureRecords[1].Block);
            Assert.Null(table.SignatureRecords[1].Signature);
        }

        [Fact]
        public void ShouldIgnorePaddingAfterGlyphThresholds()
        {
            var table = Parse("LTSH", [0, 0, 0, 3, 1, 26, 255, 0]).LtshTable!;
            Assert.Equal(new byte[] { 1, 26, 255 }, table.YPixels);
            Assert.Throws<InvalidDataException>(() => Parse("LTSH", [0, 0, 0, 2, 1]));
        }

        [Theory]
        [InlineData(5, 2)]
        [InlineData(15, 7)]
        [InlineData(19, 8)]
        [InlineData(19, 21)]
        [InlineData(27, 2)]
        public void ShouldRejectInvalidSignatureRanges(int index, byte value)
        {
            byte[] data = [
                0, 0, 0, 1, 0, 1, 0, 0,
                0, 0, 0, 1, 0, 0, 0, 9, 0, 0, 0, 20,
                0, 0, 0, 0, 0, 0, 0, 1, 42
            ];
            data[index] = value;
            Assert.Throws<InvalidDataException>(() => Parse("DSIG", data));
        }

        [Fact]
        public void ShouldShareCollectionSignatureAcrossFaces()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(path, [
                    116, 116, 99, 102, 0, 2, 0, 0, 0, 0, 0, 2,
                    0, 0, 0, 32, 0, 0, 0, 44,
                    68, 83, 73, 71, 0, 0, 0, 8, 0, 0, 0, 56,
                    0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                    0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                    0, 0, 0, 1, 0, 0, 0, 1
                ]);
                var fonts = TrueTypeFont.FromCollectionFile(path);
                Assert.NotNull(fonts[0].CollectionDsigTable);
                Assert.Same(fonts[0].CollectionDsigTable, fonts[1].CollectionDsigTable);
                Assert.All(fonts, f => Assert.Null(f.DsigTable));
            }
            finally
            {
                File.Delete(path);
            }
        }

        private static TrueTypeFont Parse(string tag, byte[] payload)
        {
            var bytes = new byte[28 + payload.Length + 8];
            bytes[1] = 1;
            bytes[5] = 1;
            Encoding.ASCII.GetBytes(tag).CopyTo(bytes, 12);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20), 28);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(24), (uint)payload.Length);
            payload.CopyTo(bytes, 28);
            using var reader = new FontReader(new MemoryStream(bytes));
            return TrueTypeFont.FromStream(reader, "test");
        }
    }
}

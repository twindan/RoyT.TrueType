using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Merg;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class ConsolasTablesTest
    {
        [Fact]
        public void ShouldReadInstalledConsolas()
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "consola.ttf");
            var font = TrueTypeFont.FromFile(path);
            var merg = font.MergTable!;
            Assert.Equal(0, merg.Version);
            Assert.Equal(1, merg.MergeClassCount);
            Assert.Empty(merg.ClassDefinitions);
            Assert.Equal(MergeFlags.None, merg.GetMergeFlags(1, 2));

            var meta = font.MetaTable!;
            Assert.Equal(1u, meta.Version);
            Assert.Contains("Latn", meta.DesignLanguages);
            Assert.Contains("Cyrl", meta.SupportedLanguages);

            var entry = font.TableRecordEntries["prep"];
            var bytes = File.ReadAllBytes(path);
            Assert.NotEmpty(font.PrepTable!.Instructions);
            Assert.Equal(bytes.AsSpan((int)entry.Offset, (int)entry.Length).ToArray(), font.PrepTable.Instructions);
        }

        [Fact]
        public void ShouldResolveBothClassFormatsInLogicalOrder()
        {
            var table = Parse("MERG", [
                0, 0, 0, 2, 0, 10, 0, 2, 0, 14,
                0, 0x21, 0x56, 0,
                0, 18, 0, 28,
                0, 1, 0, 5, 0, 2, 0, 1, 0, 2,
                0, 2, 0, 1, 0, 9, 0, 11, 0, 1
            ]).MergTable!;

            Assert.Equal(0, table.GetMergeClass(4));
            Assert.Equal(1, table.GetMergeClass(5));
            Assert.Equal(1, table.GetMergeClass(10));
            Assert.Equal(MergeFlags.MergeLtr | MergeFlags.GroupRtl, table.GetMergeFlags(4, 5));
            Assert.Equal(MergeFlags.GroupLtr | MergeFlags.SecondIsSubordinateLtr |
                MergeFlags.MergeRtl | MergeFlags.SecondIsSubordinateRtl, table.GetMergeFlags(10, 4));
            Assert.Equal(MergeFlags.None, table.GetMergeFlags(6, 5));
        }

        [Fact]
        public void ShouldIgnoreOverlappingClassDefinitions()
        {
            Assert.Null(Parse("MERG", [
                0, 0, 0, 1, 0, 10, 0, 2, 0, 12, 0, 0,
                0, 16, 0, 16,
                0, 1, 0, 5, 0, 1, 0, 0
            ]).MergTable);
        }

        [Fact]
        public void ShouldIgnoreOutOfOrderRangesWithinOneDefinition()
        {
            Assert.Null(Parse("MERG", [
                0, 0, 0, 1, 0, 10, 0, 1, 0, 12, 0, 0,
                0, 14, 0, 2, 0, 2,
                0, 9, 0, 10, 0, 0,
                0, 5, 0, 6, 0, 0
            ]).MergTable);
        }

        [Fact]
        public void ShouldPreservePrivateMetadataAndReadUnalignedLanguageTags()
        {
            var table = Parse("meta", [
                0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2,
                .. "dlng"u8, 0, 0, 0, 43, 0, 0, 0, 11,
                .. "TEST"u8, 0, 0, 0, 40, 0, 0, 0, 3,
                255, 0, 128, .. "Latn, pl-PL"u8
            ]).MetaTable!;
            Assert.Equal(new[] { "Latn", "pl-PL" }, table.DesignLanguages);
            Assert.Empty(table.SupportedLanguages);
            Assert.Equal("TEST", table.DataMaps[1].Tag);
            Assert.Equal(new byte[] { 255, 0, 128 }, table.DataMaps[1].Data);
        }

        [Fact]
        public void ShouldStayWithinDeclaredLengths()
        {
            Assert.Throws<InvalidDataException>(() => Parse("MERG", [
                0, 0, 0, 2, 0, 10, 0, 0, 0, 0, 0, 1, 2
            ]));
            Assert.Throws<InvalidDataException>(() => Parse("meta", [
                0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1,
                .. "TEST"u8, 0, 0, 0, 28, 0, 0, 0, 1
            ]));
            Assert.Empty(Parse("prep", []).PrepTable!.Instructions);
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

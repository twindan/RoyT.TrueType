using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class TableBoundsTest
    {
        [Theory]
        [InlineData(3)]
        [InlineData(11)]
        [InlineData(27)]
        public void ShouldRejectTruncatedDirectory(int length)
        {
            var bytes = new byte[length];
            bytes[1] = 1;
            if (length >= 6)
            {
                bytes[5] = 1;
            }
            using var reader = new FontReader(new MemoryStream(bytes));
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(reader, "test"));
        }

        [Theory]
        [InlineData(28u, 1u)]
        [InlineData(29u, 0u)]
        [InlineData(uint.MaxValue, 2u)]
        [InlineData(28u, uint.MaxValue)]
        public void ShouldValidateEvenUnknownTables(uint offset, uint length)
        {
            using var reader = CreateFont("TEST", offset, length, Array.Empty<byte>());
            var error = Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(reader, "test"));
            Assert.Contains("TEST", error.Message);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.TryGetTablePosition(reader, "TEST", out _));
        }

        [Fact]
        public void ShouldNotReadHeadFieldsFromFollowingData()
        {
            using var reader = CreateFont("head", 28, 53, new byte[54]);
            reader.Seek(12);
            var entry = TableRecordEntry.FromReader(reader);
            var error = Assert.Throws<InvalidDataException>(() => HeadTable.FromReader(reader, entry));
            Assert.Contains("head", error.Message);
            Assert.Equal(28 + 52, reader.Position);
            Assert.True(TrueTypeFont.TryGetTablePosition(reader, "head", out _));
        }

        [Fact]
        public void ShouldRejectCmapSubtableOffsetOutsideDeclaredLength()
        {
            using var reader = CreateFont("cmap", 28, 12, new byte[]
            {
                0, 0, 0, 1, 0, 3, 0, 1, 0, 0, 0, 14,
                0, 0, 0, 14
            });
            var error = Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(reader, "test"));
            Assert.Contains("cmap", error.Message);
        }

        [Fact]
        public void ShouldReadCombinedHeadFlagsAndStyles()
        {
            var bytes = new byte[54];
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(16), (1 << 14) | (1 << 4));
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(44), (1 << 0) | (1 << 1));
            using var reader = CreateFont("head", 28, 54, bytes);
            reader.Seek(12);
            var head = HeadTable.FromReader(reader, TableRecordEntry.FromReader(reader));

            Assert.Equal(HeadFlags.LastResort | HeadFlags.InstructionsAlterAdvanceWidth, head.Flags);
            Assert.Equal(MacStyleFlags.Bold | MacStyleFlags.Italic, head.MacStyle);
        }

        [Theory]
        [InlineData(0, 0, FamilyClass.None)]
        [InlineData(8, 0, FamilyClass.SansSerif)]
        [InlineData(8, 2, FamilyClass.SansSerifHumanist)]
        [InlineData(5, 2, FamilyClass.SlabSerifHumanist)]
        [InlineData(255, 255, (FamilyClass)(-1))]
        public void ShouldReadFamilyClassAndSubclass(byte family, byte subclass, FamilyClass expected)
        {
            var bytes = new byte[78];
            bytes[30] = family;
            bytes[31] = subclass;
            using var reader = CreateFont("OS/2", 28, 78, bytes);
            reader.Seek(12);
            var os2 = Os2Table.FromReader(reader, TableRecordEntry.FromReader(reader));

            Assert.Equal(expected, os2.SFamilyClass);
        }

        [Fact]
        public void ShouldReadUnicodeRangeWordsAndPreserveReservedBits()
        {
            var bytes = new byte[78];
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(42), (1u << 31) | (1 << 0));
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(46), 1u << 31);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(50), 1u << 31);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(54), (1u << 31) | (1 << 26));
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(62), (1 << 5) | (1 << 7));
            using var reader = CreateFont("OS/2", 28, 78, bytes);
            reader.Seek(12);
            var os2 = Os2Table.FromReader(reader, TableRecordEntry.FromReader(reader));

            Assert.Equal(UnicodeRange1Flags.BasicLatin | UnicodeRange1Flags.GeneralPunctuation, os2.UlUnicodeRange1);
            Assert.Equal(UnicodeRange2Flags.ArabicPresentationFormsA, os2.UlUnicodeRange2);
            Assert.Equal(UnicodeRange3Flags.NewTaiLue, os2.UlUnicodeRange3);
            Assert.Equal(UnicodeRange4Flags.DominoAndMahjongTiles | (UnicodeRange4Flags)(1u << 31), os2.UlUnicodeRange4);
            Assert.Equal(FontSelectionFlags.Bold | FontSelectionFlags.UseTypoMetrics, os2.FsSelection);
        }

        private static FontReader CreateFont(string tag, uint offset, uint length, byte[] payload)
        {
            var bytes = new byte[28 + payload.Length];
            bytes[1] = 1;
            bytes[5] = 1;
            Encoding.ASCII.GetBytes(tag).CopyTo(bytes, 12);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20), offset);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(24), length);
            payload.CopyTo(bytes, 28);
            return new FontReader(new MemoryStream(bytes));
        }
    }
}

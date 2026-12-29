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

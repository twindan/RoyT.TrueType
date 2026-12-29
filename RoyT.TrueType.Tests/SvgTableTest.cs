using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Svg;
using System;
using System.IO;
using System.Text;
using System.Xml.Linq;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class SvgTableTest
    {
        [Fact]
        public void ShouldReadCompressedHaskligDocumentsAfterClosingFontStream()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "Hasklig-Medium.otf");
            var font = TrueTypeFont.FromFile(path);
            Assert.Equal(0.5f, font.MaxpTable.Version);
            Assert.Equal(1629, font.MaxpTable.NumGlyphs);

            var table = font.SvgTable;
            Assert.Equal(0, table.Version);
            Assert.Equal(10u, table.SvgDocumentListOffset);
            Assert.Equal(13, table.DocumentRecords.Count);
            var first = table.DocumentRecords[0];
            Assert.Equal(1561, first.StartGlyphId);
            Assert.Equal(158u, first.SvgDocOffset);
            Assert.Equal(232u, first.SvgDocLength);
            Assert.False(table.TryGetDocument(1566, out _));

            foreach (var record in table.DocumentRecords)
            {
                Assert.True(record.IsCompressed);
                Assert.Equal(record.StartGlyphId, record.EndGlyphId);
                Assert.True(table.TryGetDocument(record.StartGlyphId, out var svg));
                Assert.Same(record.Document, svg);
                var root = XElement.Parse(svg);
                Assert.Equal("svg", root.Name.LocalName);
                Assert.Equal($"glyph{record.StartGlyphId}", root.Attribute("id")?.Value);
            }
        }

        [Fact]
        public void ShouldReturnEmptyTableForGoogleSans()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf");
            var table = TrueTypeFont.FromFile(path).SvgTable;
            Assert.Same(SvgTable.Empty, table);
            Assert.False(table.TryGetDocument(0, out _));
        }

        [Fact]
        public void ShouldSharePlainUtf8DocumentAcrossDisjointRanges()
        {
            var table = Parse(CreateTable());
            Assert.False(table.DocumentRecords[0].IsCompressed);
            Assert.True(table.TryGetDocument(2, out var first));
            Assert.Equal(Markup, first);
            Assert.True(table.TryGetDocument(3, out var last));
            Assert.Same(first, last);
            Assert.False(table.TryGetDocument(4, out _));
            Assert.True(table.TryGetDocument(5, out var shared));
            Assert.Same(first, shared);
            Assert.False(table.TryGetDocument(6, out _));
        }

        [Theory]
        [InlineData(5, 0)]   // Null list offset
        [InlineData(13, 0)]  // Empty document list
        [InlineData(17, 1)]  // Reversed range
        [InlineData(27, 3)]  // Overlapping ranges
        [InlineData(21, 1)]  // Offset inside the record array
        [InlineData(25, 0)]  // Zero document length
        [InlineData(25, 255)] // Document extends past table
        public void ShouldRejectInvalidRecords(int index, byte value)
        {
            var data = CreateTable();
            data[index] = value;
            Assert.Throws<InvalidDataException>(() => Parse(data));
        }

        private const string Markup = "<svg><title>音</title><g id='glyph2'/><g id='glyph3'/><g id='glyph5'/></svg>";

        private static byte[] CreateTable()
        {
            var bytes = Encoding.UTF8.GetBytes(Markup);
            var length = checked((byte)bytes.Length);
            using var stream = new MemoryStream();
            stream.Write(new byte[]
            {
                0, 0, 0, 0, 0, 12, 0, 0, 0, 0, 0, 0, // Header and padding
                0, 2,
                0, 2, 0, 3, 0, 0, 0, 26, 0, 0, 0, length,
                0, 5, 0, 5, 0, 0, 0, 26, 0, 0, 0, length
            });
            stream.Write(bytes);
            return stream.ToArray();
        }

        private static SvgTable Parse(byte[] data)
        {
            using var stream = new MemoryStream();
            stream.Write(new byte[] { 83, 86, 71, 32, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, checked((byte)data.Length) });
            stream.Write(data);
            stream.Position = 0;
            using var reader = new FontReader(stream);
            return SvgTable.FromReader(reader, TableRecordEntry.FromReader(reader));
        }
    }
}

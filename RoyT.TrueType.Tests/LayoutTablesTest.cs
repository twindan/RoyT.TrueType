using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Gdef;
using RoyT.TrueType.Tables.Gpos;
using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class LayoutTablesTest
    {
        [Fact]
        public void ShouldReadGoogleSansLayoutAndGlyphOffsets()
        {
            var font = TrueTypeFont.FromFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf"));
            var gdef = Assert.IsType<GdefTable>(font.GdefTable);
            Assert.Equal(GlyphClass.Base, gdef.GetGlyphClass(1));
            Assert.Equal(86, gdef.MarkGlyphSets.Count);
            Assert.Equal(77, gdef.LigatureCarets.Count);
            Assert.Equal(3, gdef.ItemVariationStore!.AxisCount);

            var axis = font.BaseTable!.HorizontalAxis!;
            Assert.Null(font.BaseTable.VerticalAxis);
            Assert.Equal("romn", Assert.Single(axis.BaselineTags));
            Assert.Equal(20, axis.Scripts.Count);
            Assert.Equal(0, Assert.Single(axis.Scripts.First(s => s.ScriptTag == "arab").BaseValues!.Coordinates).Coordinate);

            var gpos = font.GposTable!;
            Assert.Equal(31, gpos.Scripts.Count);
            Assert.Equal(38, gpos.Features.Count);
            Assert.Equal(328, gpos.Lookups.Count);
            Assert.Contains(gpos.Features, f => f.FeatureTag == "kern");
            var pairs = Assert.IsType<PairAdjustment>(gpos.Lookups[12].Subtables[0]);
            Assert.Equal(-40, pairs.GetPair(6668, 6421)!.First!.XAdvance);
            Assert.Equal(new DeltaSetIndex(0, 30), pairs.PairSets[0][1].First!.XAdvanceDevice!.VariationIndex);
            Assert.Null(pairs.GetPair(1, 6421));
            Assert.DoesNotContain(gpos.Lookups.SelectMany(l => l.Subtables), t =>
                t is UnsupportedPositioning or ExtensionPositioning { Subtable: UnsupportedPositioning });

            var loca = font.LocaTable!;
            Assert.Equal(font.MaxpTable!.NumGlyphs + 1, loca.Offsets.Count);
            Assert.Equal(40u, loca.Offsets[1]);
            Assert.Equal(70u, loca.GetGlyphLength(1));
        }

        [Fact]
        public void ShouldPreservePermutedCoverageIndicesUnlessStrict()
        {
            byte[] data = [
                0, 1, 0, 0, 0, 10, 0, 12, 0, 14, 0, 0, 0, 0,
                0, 1, 0, 4, 0, 1, 0, 0, 0, 1, 0, 8,
                0, 2, 0, 12, 0, 3, 0, 70, 0, 40, 0, 50,
                0, 2, 0, 2, 0, 4, 0, 5, 0, 1, 0, 7, 0, 7, 0, 0
            ];
            using var reader = Create("GSUB", data);
            var lookup = TrueTypeFont.FromStream(reader, "test").GsubTable!.Lookups[0];
            var single = Assert.IsType<SingleSubstitution>(lookup.Subtables[0]);
            Assert.True(single.TrySubstitute(5, out var last));
            Assert.Equal(50, last);
            Assert.True(single.TrySubstitute(7, out var first));
            Assert.Equal(70, first);

            using var strict = Create("GSUB", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(strict, "test", TrueTypeFontOpenFlags.Strict));

            data[^7] = 2; // Missing index 1.
            using var gap = Create("GSUB", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(gap, "test"));
            data[^7] = 0; // Both ranges start at index 0.
            using var duplicate = Create("GSUB", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(duplicate, "test"));
        }

        [Fact]
        public void ShouldReadGlyphClassesAtOffsetTenUnlessStrict()
        {
            byte[] data = [
                0, 1, 0, 0, 0, 10, 0, 0, 0, 0,
                0, 2, 0, 2, 0, 4, 0, 6, 0, 2, 0, 8, 0, 9, 0, 3
            ];
            using var reader = Create("GDEF", data);
            var gdef = TrueTypeFont.FromStream(reader, "test").GdefTable!;
            Assert.Equal(GlyphClass.Ligature, gdef.GetGlyphClass(5));
            Assert.Equal(GlyphClass.Mark, gdef.GetGlyphClass(9));
            Assert.Null(gdef.MarkAttachClassDef);

            using var strict = Create("GDEF", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(strict, "test", TrueTypeFontOpenFlags.Strict));

            data[11] = 3; // The glyph class definition itself must still be valid.
            using var invalid = Create("GDEF", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(invalid, "test"));
        }

        [Fact]
        public void ShouldIgnoreOrphanedAttachmentCoverageUnlessStrict()
        {
            byte[] data = [
                0, 1, 0, 0, 0, 0, 0, 12, 0, 0, 0, 0,
                0, 4, 0, 0, 0, 1, 0, 1, 0, 7
            ];
            using var reader = Create("GDEF", data);
            var gdef = TrueTypeFont.FromStream(reader, "test").GdefTable!;
            Assert.Null(gdef.AttachCoverage);
            Assert.Empty(gdef.AttachPoints);

            using var strict = Create("GDEF", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(strict, "test", TrueTypeFontOpenFlags.Strict));
        }

        [Fact]
        public void ShouldInferZeroCoverageIndicesOnlyForMatchingPairSets()
        {
            byte[] data = [
                0, 1, 0, 0, 0, 10, 0, 12, 0, 14, 0, 0, 0, 0,
                0, 1, 0, 4, 0, 2, 0, 0, 0, 1, 0, 8,
                0, 1, 0, 34, 0, 4, 0, 0, 0, 3, 0, 16, 0, 22, 0, 28,
                0, 1, 0, 9, 0, 10, 0, 1, 0, 9, 0, 20, 0, 1, 0, 9, 0, 30,
                0, 2, 0, 2, 0, 4, 0, 5, 0, 0, 0, 7, 0, 7, 0, 0
            ];
            using var reader = Create("GPOS", data);
            var lookup = TrueTypeFont.FromStream(reader, "test").GposTable!.Lookups[0];
            var pairs = Assert.IsType<PairAdjustment>(lookup.Subtables[0]);
            Assert.Equal(20, pairs.GetPair(5, 9)!.First!.XAdvance);
            Assert.Null(pairs.GetPair(6, 9));
            Assert.Equal(30, pairs.GetPair(7, 9)!.First!.XAdvance);

            using var strict = Create("GPOS", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(strict, "test", TrueTypeFontOpenFlags.Strict));

            data[^1] = 2; // Correct start index for the second range.
            using var valid = Create("GPOS", data);
            var font = TrueTypeFont.FromStream(valid, "test", TrueTypeFontOpenFlags.Strict);
            Assert.Equal(2, font.GposTable!.Lookups[0].Subtables[0].Coverage!.GetIndex(7));

            data[^1] = 1; // An explicit but inconsistent index.
            using var invalid = Create("GPOS", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(invalid, "test"));
            data[^1] = 0;
            data[^3] = 8; // Four glyphs but only three pair sets.
            using var mismatch = Create("GPOS", data);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(mismatch, "test"));
        }

        [Fact]
        public void ShouldReadShortOffsetsAndEmptyGlyphs()
        {
            using var reader = Create("loca", [0, 0, 0, 4, 0, 4, 0x80, 1]);
            reader.Seek(12);
            var entry = TableRecordEntry.FromReader(reader);
            var table = LocaTable.FromReader(reader, entry, 0, 3);
            Assert.Equal(new uint[] { 0, 8, 8, 65538 }, table.Offsets);
            Assert.Equal(0u, table.GetGlyphLength(1));
            Assert.Throws<InvalidDataException>(() => LocaTable.FromReader(reader, entry, 1, 3));
            Assert.Throws<InvalidDataException>(() => LocaTable.FromReader(reader, entry, 2, 3));
            reader.Seek(0);
            Assert.Null(TrueTypeFont.FromStream(reader, "no head or maxp").LocaTable);
        }

        [Fact]
        public void ShouldReadAttachmentPointsAndPointCarets()
        {
            using var reader = Create("GDEF", [
                0, 1, 0, 0, 0, 0, 0, 12, 0, 30, 0, 0,
                0, 6, 0, 1, 0, 12, 0, 1, 0, 1, 0, 7, 0, 2, 0, 3, 0, 8,
                0, 6, 0, 1, 0, 12, 0, 1, 0, 1, 0, 9, 0, 1, 0, 4, 0, 2, 0, 5
            ]);
            var table = TrueTypeFont.FromStream(reader, "test").GdefTable!;
            Assert.Equal(new ushort[] { 3, 8 }, table.AttachPoints[table.AttachCoverage!.GetIndex(7)]);
            Assert.Equal((ushort)5, Assert.Single(table.LigatureCarets[table.LigatureCoverage!.GetIndex(9)]).PointIndex);
        }

        [Fact]
        public void ShouldDecodeSignedDeviceDeltasOnVerticalBaseline()
        {
            using var reader = Create("BASE", [
                0, 1, 0, 0, 0, 0, 0, 8,
                0, 4, 0, 10, 0, 1, 114, 111, 109, 110,
                0, 1, 108, 97, 116, 110, 0, 8,
                0, 6, 0, 0, 0, 0, 0, 0, 0, 1, 0, 6,
                0, 3, 255, 246, 0, 6, 0, 10, 0, 13, 0, 1, 0x6c, 0
            ]);
            var axis = TrueTypeFont.FromStream(reader, "test").BaseTable!.VerticalAxis!;
            var coord = axis.Scripts[0].BaseValues!.Coordinates[0];
            Assert.Equal(-10, coord.Coordinate);
            Assert.Equal(new sbyte[] { 1, -2, -1, 0 }, coord.Device!.Deltas);
        }

        [Fact]
        public void ShouldResolveCursiveExtensionAndNullableAnchors()
        {
            using var reader = Create("GPOS", [
                0, 1, 0, 0, 0, 10, 0, 12, 0, 14, 0, 0, 0, 0,
                0, 1, 0, 4, 0, 9, 0, 0, 0, 1, 0, 8,
                0, 1, 0, 3, 0, 0, 0, 8,
                0, 1, 0, 10, 0, 1, 0, 0, 0, 16,
                0, 1, 0, 1, 0, 3, 0, 2, 0, 10, 255, 255, 0, 7
            ]);
            var lookup = TrueTypeFont.FromStream(reader, "test").GposTable!.Lookups[0];
            var extension = Assert.IsType<ExtensionPositioning>(lookup.Subtables[0]);
            var record = Assert.Single(Assert.IsType<CursivePositioning>(extension.Subtable).Records);
            Assert.Null(record.Entry);
            Assert.Equal(new Anchor(2, 10, -1, 7), record.Exit);
        }

        [Theory]
        [InlineData("GDEF")]
        [InlineData("GPOS")]
        [InlineData("BASE")]
        public void ShouldRejectOffsetsOutsideLayoutTable(string tag)
        {
            using var reader = Create(tag, [0, 1, 0, 0, 0, 12, 0, 12, 0, 12, 0, 0]);
            Assert.Throws<InvalidDataException>(() => TrueTypeFont.FromStream(reader, "test"));
        }

        private static FontReader Create(string tag, byte[] payload)
        {
            var bytes = new byte[28 + payload.Length + 16];
            bytes[1] = 1;
            bytes[5] = 1;
            System.Text.Encoding.ASCII.GetBytes(tag).CopyTo(bytes, 12);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20), 28);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(24), (uint)payload.Length);
            payload.CopyTo(bytes, 28);
            return new FontReader(new MemoryStream(bytes));
        }
    }
}

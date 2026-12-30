using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Colr;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Buffers.Binary;
using System.IO;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class ColrTableTest
    {
        [Fact]
        public void ShouldReadOrderedVersionZeroLayersAndForeground()
        {
            var table = Parse([
                0, 0, 0, 2, 0, 0, 0, 14, 0, 0, 0, 26, 0, 3,
                0, 5, 0, 0, 0, 2, 0, 9, 0, 1, 0, 2,
                0, 11, 0, 4, 0, 12, 255, 255, 0, 14, 0, 0
            ]);

            Assert.Equal(0, table.Version);
            Assert.Null(table.GetPaint(5));
            Assert.Empty(table.GetLayers(6));
            Assert.Equal(new LayerRecord(11, 4), table.GetLayers(5)[0]);
            Assert.True(table.GetLayers(5)[1].UsesForeground);
            Assert.Equal(new LayerRecord(14, 0), table.GetLayers(9)[1]);
        }

        [Fact]
        public void ShouldResolveRelativeOffsetsAndSharedPaintsAlongsideFallbackLayers()
        {
            var table = Parse([
                0, 1, 0, 1, 0, 0, 0, 34, 0, 0, 0, 40, 0, 1,
                0, 0, 0, 44, 0, 0, 0, 60, 0, 0, 0, 89, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 5, 0, 0, 0, 1, 0, 6, 0, 2,
                // BaseGlyphList at 44 with a PaintColrLayers root.
                0, 0, 0, 1, 0, 5, 0, 0, 0, 10, 1, 2, 0, 0, 0, 0,
                // LayerList at 60. Two glyphs share one solid paint.
                0, 0, 0, 2, 0, 0, 0, 12, 0, 0, 0, 18,
                10, 0, 0, 12, 0, 7, 10, 0, 0, 6, 0, 8,
                2, 255, 255, 0x20, 0,
                // ClipList at 89 with a variable clip box.
                1, 0, 0, 0, 1, 0, 5, 0, 9, 0, 0, 12,
                2, 255, 246, 0, 0, 0, 100, 0, 120, 0, 0, 0, 7
            ]);
            Assert.Equal(new LayerRecord(6, 2), Assert.Single(table.GetLayers(5)));
            var root = Assert.IsType<PaintColrLayers>(table.GetPaint(5));
            Assert.Equal(2, root.NumLayers);
            var first = Assert.IsType<PaintGlyph>(table.LayerList[(int)root.FirstLayerIndex]);
            var last = Assert.IsType<PaintGlyph>(table.LayerList[1]);
            Assert.Equal(7, first.GlyphId);
            Assert.Equal(8, last.GlyphId);
            Assert.Same(first.Paint, last.Paint);
            var solid = Assert.IsType<PaintSolid>(first.Paint);
            Assert.Equal(0.5f, solid.Alpha);
            Assert.True(solid.UsesForeground);
            var clip = Assert.Single(table.Clips);
            Assert.Equal(-10, clip.ClipBox.XMin);
            Assert.Equal(7u, clip.ClipBox.VarIndexBase);
        }

        [Fact]
        public void ShouldReadVariableGradientAndComposite()
        {
            var table = Parse(VersionOne([
                32, 0, 0, 8, 3, 0, 0, 17,
                3, 0, 2, 0x40, 0, 0, 0, 0, 4,
                5, 0, 0, 20, 255, 255, 0, 2, 0, 3, 0, 4, 0, 5, 0, 6, 0, 0, 0, 8,
                2, 0, 2,
                0, 0, 0, 1, 0x40, 0, 0, 0, 0, 14,
                0x40, 0, 0, 2, 0x20, 0, 0, 0, 0, 16
            ]));
            var composite = Assert.IsType<PaintComposite>(table.GetPaint(5));
            Assert.Equal(CompositeMode.SourceOver, composite.CompositeMode);
            Assert.Equal(4u, composite.SourcePaint.VarIndexBase);
            var gradient = Assert.IsType<PaintLinearGradient>(composite.BackdropPaint);
            Assert.Equal(-1, gradient.X0);
            Assert.Equal(6, gradient.Y2);
            Assert.Equal(8u, gradient.VarIndexBase);
            Assert.Equal(ExtendMode.Reflect, gradient.ColorLine.Extend);
            Assert.Equal(new ColorStop(1, 2, 0.5f, 16), gradient.ColorLine.ColorStops[1]);
        }

        [Fact]
        public void ShouldReadUnsignedRadiiAndSignedSweepAngles()
        {
            var radial = Assert.IsType<PaintRadialGradient>(Parse(VersionOne([
                6, 0, 0, 16, 0, 0, 0, 1, 0x80, 1, 0, 2, 0, 3, 0, 4,
                1, 0, 1, 0, 0, 0, 1, 0x40, 0
            ])).GetPaint(5));
            Assert.Equal(32769, radial.Radius0);
            var sweep = Assert.IsType<PaintSweepGradient>(Parse(VersionOne([
                8, 0, 0, 12, 0, 1, 0, 2, 0xc0, 0, 0x40, 0,
                0, 0, 1, 0, 0, 0, 1, 0x40, 0
            ])).GetPaint(5));
            Assert.Equal(-1f, sweep.StartAngle);
            Assert.Equal(1f, sweep.EndAngle);
        }

        [Fact]
        public void ShouldResolveTransformChainAndVariableAffineMatrix()
        {
            var table = Parse(VersionOne([
                13, 0, 0, 35, 0, 0, 7,
                0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0,
                255, 255, 0x80, 0, 0, 2, 0, 0, 0, 0, 0, 3,
                14, 0, 0, 8, 0, 10, 255, 252,
                23, 0, 0, 14, 0x20, 0, 0, 5, 0, 6, 0, 0, 0, 9,
                24, 0, 0, 6, 0x10, 0,
                30, 0, 0, 12, 0xf0, 0, 0x20, 0, 0, 4, 0, 5,
                2, 0, 1, 0x40, 0
            ]));
            var matrix = Assert.IsType<PaintTransform>(table.GetPaint(5));
            Assert.Equal(-0.5f, matrix.Dx);
            Assert.Equal(3u, matrix.VarIndexBase);
            var translate = Assert.IsType<PaintTranslate>(matrix.Paint);
            Assert.Equal(-4, translate.Dy);
            var scale = Assert.IsType<PaintScale>(translate.Paint);
            Assert.Equal(0.5f, scale.ScaleY);
            Assert.Equal(6, scale.CenterY);
            Assert.Equal(9u, scale.VarIndexBase);
            var rotate = Assert.IsType<PaintRotate>(scale.Paint);
            Assert.Equal(0.25f, rotate.Angle);
            var skew = Assert.IsType<PaintSkew>(rotate.Paint);
            Assert.Equal(-0.25f, skew.XSkewAngle);
            Assert.Equal(4, skew.CenterX);
            Assert.IsType<PaintSolid>(skew.Paint);
        }

        [Fact]
        public void ShouldResolveLongAndImplicitVariationIndices()
        {
            byte[] root = [3, 0, 1, 0x40, 0, 0, 0, 0, 0];
            byte[] store = [
                0, 1, 0, 0, 0, 12, 0, 1, 0, 0, 0, 22,
                0, 1, 0, 1, 0, 0, 0x40, 0, 0x40, 0,
                0, 2, 0x80, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0
            ];
            byte[] bytes = [.. VersionOne(root), 1, 0, 0, 0, 0, 1, 1, .. store];
            bytes[29] = 53;
            bytes[33] = 60;
            var table = Parse(bytes);
            Assert.Equal(new DeltaSetIndex(0, 1), table.GetDeltaSetIndex(0, 0));
            Assert.Equal(65536f, table.ItemVariationStore!.GetDelta(table.GetDeltaSetIndex(0, 2), [1f]));
            Assert.True(table.GetDeltaSetIndex(uint.MaxValue, 0).IsNone);
            bytes[29] = 0;
            Assert.Equal(new DeltaSetIndex(2, 3), Parse(bytes).GetDeltaSetIndex(0x20000, 3));
        }

        [Fact]
        public void ShouldResolveAnotherBaseGlyphWithoutTreatingItAsACycle()
        {
            var table = Parse([
                0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 34, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 2, 0, 5, 0, 0, 0, 16, 0, 9, 0, 0, 0, 19,
                11, 0, 9, 10, 0, 0, 6, 0, 20, 2, 0, 2, 0x40, 0
            ]);
            var reference = Assert.IsType<PaintColrGlyph>(table.GetPaint(5));
            var glyph = Assert.IsType<PaintGlyph>(table.GetPaint(reference.GlyphId));
            Assert.Equal(20, glyph.GlyphId);
            Assert.Equal(2, Assert.IsType<PaintSolid>(glyph.Paint).PaletteIndex);
        }

        [Fact]
        public void ShouldSkipCyclesAndUnknownPaints()
        {
            Assert.IsType<IgnoredPaint>(Parse(VersionOne([11, 0, 5])).GetPaint(5));
            Assert.IsType<IgnoredPaint>(Parse(VersionOne([99])).GetPaint(5));
        }

        [Fact]
        public void ShouldRejectInvalidOffsetsAndLayerRanges()
        {
            Assert.Throws<InvalidDataException>(() => Parse(VersionOne([10, 255, 255, 255, 0, 1])));
            Assert.Throws<InvalidDataException>(() => Parse(VersionOne([1, 1, 0, 0, 0, 0])));
            Assert.Throws<InvalidDataException>(() => Parse(VersionOne([2, 0, 1, 0])));
            Assert.Throws<InvalidDataException>(() => Parse([
                0, 0, 0, 1, 0, 0, 0, 14, 0, 0, 0, 20, 0, 1,
                0, 1, 0, 0, 0, 2, 0, 2, 0, 1
            ]));
        }

        private static byte[] VersionOne(byte[] paint) =>
        [
            0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 34, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 1, 0, 5, 0, 0, 0, 10, .. paint
        ];

        private static ColrTable Parse(byte[] table)
        {
            var bytes = new byte[28 + table.Length + 8]; // Bytes beyond COLR must remain inaccessible.
            bytes[1] = 1;
            bytes[5] = 1;
            "COLR"u8.CopyTo(bytes.AsSpan(12));
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20), 28);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(24), (uint)table.Length);
            table.CopyTo(bytes, 28);
            using var reader = new FontReader(new MemoryStream(bytes));
            return TrueTypeFont.FromStream(reader, "test").ColrTable!;
        }
    }
}

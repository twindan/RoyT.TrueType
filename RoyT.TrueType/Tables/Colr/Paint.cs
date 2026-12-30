using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Colr
{
    /// <summary>
    /// One node in a COLR version 1 paint graph. Coordinates are in font units.
    /// </summary>
    public abstract class Paint(byte format, uint? varIndexBase = null)
    {
        public byte Format { get; } = format;
        public uint? VarIndexBase { get; } = varIndexBase;
    }

    public sealed class PaintColrLayers : Paint
    {
        internal PaintColrLayers(uint first, byte count) : base(1)
        {
            FirstLayerIndex = first;
            NumLayers = count;
        }

        /// <summary>Index into ColrTable.LayerList.</summary>
        public uint FirstLayerIndex { get; }
        public byte NumLayers { get; }
    }

    public sealed class PaintSolid(byte format, ushort paletteIndex, float alpha, uint? varIndexBase)
        : Paint(format, varIndexBase)
    {
        public ushort PaletteIndex { get; } = paletteIndex;
        public bool UsesForeground => PaletteIndex == ColrTable.ForegroundPaletteIndex;
        public float Alpha { get; } = alpha;
    }

    public sealed class PaintGlyph(ushort glyphId, Paint paint) : Paint(10)
    {
        public ushort GlyphId { get; } = glyphId;
        public Paint Paint { get; } = paint;
    }

    public sealed class PaintColrGlyph(ushort glyphId) : Paint(11)
    {
        /// <summary>References another version 1 base glyph by ID.</summary>
        public ushort GlyphId { get; } = glyphId;
    }

    public sealed class PaintComposite(Paint source, CompositeMode mode, Paint backdrop) : Paint(32)
    {
        public Paint SourcePaint { get; } = source;
        public CompositeMode CompositeMode { get; } = mode;
        public Paint BackdropPaint { get; } = backdrop;
    }

    /// <summary>An unknown paint format or an invalid cyclic reference. Skip this node.</summary>
    public sealed class IgnoredPaint(byte format) : Paint(format) { }

    public enum CompositeMode : byte
    {
        Clear, Source, Destination, SourceOver, DestinationOver, SourceIn, DestinationIn,
        SourceOut, DestinationOut, SourceAtop, DestinationAtop, Xor, Plus, Screen, Overlay,
        Darken, Lighten, ColorDodge, ColorBurn, HardLight, SoftLight, Difference, Exclusion,
        Multiply, HslHue, HslSaturation, HslColor, HslLuminosity
    }

    public enum ExtendMode : byte { Pad, Repeat, Reflect }

    public readonly record struct ColorStop(float StopOffset, ushort PaletteIndex, float Alpha, uint? VarIndexBase)
    {
        public bool UsesForeground => PaletteIndex == ColrTable.ForegroundPaletteIndex;
    }

    public sealed class ColorLine(ExtendMode extend, IReadOnlyList<ColorStop> colorStops)
    {
        public ExtendMode Extend { get; } = extend;
        public IReadOnlyList<ColorStop> ColorStops { get; } = colorStops;
    }

    public abstract class PaintGradient(byte format, ColorLine colorLine, uint? varIndexBase) : Paint(format, varIndexBase)
    {
        public ColorLine ColorLine { get; } = colorLine;
    }

    public sealed class PaintLinearGradient(byte format, ColorLine colorLine, uint? varIndexBase)
        : PaintGradient(format, colorLine, varIndexBase)
    {
        public short X0 { get; init; }
        public short Y0 { get; init; }
        public short X1 { get; init; }
        public short Y1 { get; init; }
        public short X2 { get; init; }
        public short Y2 { get; init; }
    }

    public sealed class PaintRadialGradient(byte format, ColorLine colorLine, uint? varIndexBase)
        : PaintGradient(format, colorLine, varIndexBase)
    {
        public short X0 { get; init; }
        public short Y0 { get; init; }
        public ushort Radius0 { get; init; }
        public short X1 { get; init; }
        public short Y1 { get; init; }
        public ushort Radius1 { get; init; }
    }

    /// <summary>Angles retain their encoded F2DOT14 values. Add one and multiply by 180 for degrees.</summary>
    public sealed class PaintSweepGradient(byte format, ColorLine colorLine, uint? varIndexBase)
        : PaintGradient(format, colorLine, varIndexBase)
    {
        public short CenterX { get; init; }
        public short CenterY { get; init; }
        public float StartAngle { get; init; }
        public float EndAngle { get; init; }
    }
}

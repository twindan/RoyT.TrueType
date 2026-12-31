using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Glyf
{
    public sealed class Glyph
    {
        public short NumberOfContours { get; init; }
        public bool IsComposite => NumberOfContours < 0;
        public short XMin { get; init; }
        public short YMin { get; init; }
        public short XMax { get; init; }
        public short YMax { get; init; }
        public IReadOnlyList<ushort> EndPointsOfContours { get; init; } = [];
        public IReadOnlyList<GlyphPoint> Points { get; init; } = [];
        public IReadOnlyList<GlyphComponent> Components { get; init; } = [];
        public IReadOnlyList<byte> Instructions { get; init; } = [];
    }

    public readonly struct GlyphPoint(int x, int y, GlyphPointFlags flags)
    {
        public int X { get; } = x;
        public int Y { get; } = y;
        public GlyphPointFlags Flags { get; } = flags;
        public bool OnCurve => (Flags & GlyphPointFlags.OnCurvePoint) != 0;
    }

    [Flags]
    public enum GlyphPointFlags : byte
    {
        None = 0,
        OnCurvePoint = 1 << 0,
        XShortVector = 1 << 1,
        YShortVector = 1 << 2,
        Repeat = 1 << 3,
        XSameOrPositive = 1 << 4,
        YSameOrPositive = 1 << 5,
        OverlapSimple = 1 << 6,
    }

    public sealed class GlyphComponent
    {
        public GlyphComponentFlags Flags { get; init; }
        public ushort GlyphIndex { get; init; }
        /// <summary>Signed X offset or unsigned parent point index.</summary>
        public int Argument1 { get; init; }
        /// <summary>Signed Y offset or unsigned component point index.</summary>
        public int Argument2 { get; init; }
        public float XScale { get; init; } = 1;
        public float Scale01 { get; init; }
        public float Scale10 { get; init; }
        public float YScale { get; init; } = 1;
    }

    [Flags]
    public enum GlyphComponentFlags : ushort
    {
        None = 0,
        ArgumentsAreWords = 1 << 0,
        ArgumentsAreXYValues = 1 << 1,
        RoundXYToGrid = 1 << 2,
        HaveScale = 1 << 3,
        MoreComponents = 1 << 5,
        HaveXYScale = 1 << 6,
        HaveTwoByTwo = 1 << 7,
        HaveInstructions = 1 << 8,
        UseMyMetrics = 1 << 9,
        OverlapCompound = 1 << 10,
        ScaledComponentOffset = 1 << 11,
        UnscaledComponentOffset = 1 << 12,
    }
}

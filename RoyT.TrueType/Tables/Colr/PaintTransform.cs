namespace RoyT.TrueType.Tables.Colr
{
    public abstract class TransformedPaint(byte format, Paint paint, uint? varIndexBase) : Paint(format, varIndexBase)
    {
        public Paint Paint { get; } = paint;
    }

    public sealed class PaintTransform(byte format, Paint paint, uint? varIndexBase)
        : TransformedPaint(format, paint, varIndexBase)
    {
        public float XX { get; init; }
        public float YX { get; init; }
        public float XY { get; init; }
        public float YY { get; init; }
        public float Dx { get; init; }
        public float Dy { get; init; }
    }

    public sealed class PaintTranslate(byte format, Paint paint, uint? varIndexBase)
        : TransformedPaint(format, paint, varIndexBase)
    {
        public short Dx { get; init; }
        public short Dy { get; init; }
    }

    public sealed class PaintScale(byte format, Paint paint, uint? varIndexBase)
        : TransformedPaint(format, paint, varIndexBase)
    {
        public float ScaleX { get; init; }
        public float ScaleY { get; init; }
        public short CenterX { get; init; }
        public short CenterY { get; init; }
    }

    /// <summary>Rotation in half turns.</summary>
    public sealed class PaintRotate(byte format, Paint paint, uint? varIndexBase)
        : TransformedPaint(format, paint, varIndexBase)
    {
        public float Angle { get; init; }
        public short CenterX { get; init; }
        public short CenterY { get; init; }
    }

    /// <summary>Skew angles in half turns.</summary>
    public sealed class PaintSkew(byte format, Paint paint, uint? varIndexBase)
        : TransformedPaint(format, paint, varIndexBase)
    {
        public float XSkewAngle { get; init; }
        public float YSkewAngle { get; init; }
        public short CenterX { get; init; }
        public short CenterY { get; init; }
    }
}

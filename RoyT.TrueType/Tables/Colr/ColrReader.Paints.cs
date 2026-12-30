using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Colr
{
    internal sealed partial class ColrReader
    {
        private readonly Dictionary<int, Paint> paints = new();
        private readonly Dictionary<(int Offset, bool Variable), ColorLine> lines = new();
        private readonly Stack<(int Offset, bool Finish)> pending = new();
        private readonly HashSet<int> active = new();

        // Resolve children first without consuming the call stack for deeply nested graphs.
        // A shared node is decoded once. A reference back to an ancestor breaks that branch.
        private Paint ReadPaint(int root)
        {
            pending.Push((root, false));
            while (pending.Count > 0)
            {
                var (p, finish) = pending.Pop();
                if (finish)
                {
                    active.Remove(p);
                    if (!paints.ContainsKey(p))
                    {
                        paints[p] = CreatePaint(p);
                    }

                    continue;
                }

                if (paints.ContainsKey(p))
                {
                    continue;
                }

                byte format = U8(p);
                if (!active.Add(p))
                {
                    paints[p] = new IgnoredPaint(format);
                    continue;
                }

                pending.Push((p, true));
                switch (format)
                {
                    case 1:
                        uint first = U32(p + 2);
                        int count = U8(p + 1);
                        if ((long)first + count > layerOffsets.Length)
                        {
                            throw new InvalidDataException("Invalid COLR paint layer range");
                        }

                        for (int i = 0; i < count; i++)
                        {
                            pending.Push((layerOffsets[first + i], false));
                        }
                        break;
                    case 11:
                        if (roots.TryGetValue(U16(p + 1), out int target))
                        {
                            pending.Push((target, false));
                        }
                        else
                        {
                            paints[p] = new IgnoredPaint(format);
                        }
                        break;
                    case 10:
                    case >= 12 and <= 32:
                        if (format == 32)
                        {
                            pending.Push((Offset24(p, p + 5), false));
                        }

                        pending.Push((Offset24(p, p + 1), false));
                        break;
                }
            }

            return paints[root];
        }

        private Paint CreatePaint(int p)
        {
            byte format = U8(p);
            switch (format)
            {
                case 1:
                    return new PaintColrLayers(U32(p + 2), U8(p + 1));
                case 2:
                case 3:
                    return new PaintSolid(format, U16(p + 1), F2Dot14(p + 3), format == 3 ? U32(p + 5) : null);
                case >= 4 and <= 9:
                    return ReadGradient(p, format);
                case 10:
                    return new PaintGlyph(U16(p + 4), paints[Offset24(p, p + 1)]);
                case 11:
                    return new PaintColrGlyph(U16(p + 1));
                case >= 12 and <= 31:
                    return ReadTransform(p, format, paints[Offset24(p, p + 1)]);
                case 32:
                    var mode = (CompositeMode)U8(p + 4);
                    return new PaintComposite(paints[Offset24(p, p + 1)],
                        mode > CompositeMode.HslLuminosity ? CompositeMode.Clear : mode,
                        paints[Offset24(p, p + 5)]);
                default:
                    return new IgnoredPaint(format);
            }
        }

        private ColorLine ReadLine(int p, bool variable)
        {
            if (lines.TryGetValue((p, variable), out var line))
            {
                return line;
            }

            var extend = (ExtendMode)U8(p);
            int count = U16(p + 1);
            int size = variable ? 10 : 6;
            Require(p + 3, size * count);
            var stops = new ColorStop[count];
            for (int i = 0; i < count; i++)
            {
                int stop = p + 3 + i * size;
                stops[i] = new(F2Dot14(stop), U16(stop + 2), F2Dot14(stop + 4), variable ? U32(stop + 6) : null);
            }

            line = new ColorLine(extend > ExtendMode.Reflect ? ExtendMode.Pad : extend, stops);
            lines.Add((p, variable), line);
            return line;
        }

        private PaintGradient ReadGradient(int p, byte format)
        {
            bool variable = (format & 1) != 0;
            var line = ReadLine(Offset24(p, p + 1), variable);
            uint? index = variable ? U32(p + (format >= 8 ? 12 : 16)) : null;
            if (format >= 8)
            {
                return new PaintSweepGradient(format, line, index)
                {
                    CenterX = I16(p + 4), CenterY = I16(p + 6),
                    StartAngle = F2Dot14(p + 8), EndAngle = F2Dot14(p + 10),
                };
            }

            if (format >= 6)
            {
                return new PaintRadialGradient(format, line, index)
                {
                    X0 = I16(p + 4), Y0 = I16(p + 6), Radius0 = U16(p + 8),
                    X1 = I16(p + 10), Y1 = I16(p + 12), Radius1 = U16(p + 14),
                };
            }

            return new PaintLinearGradient(format, line, index)
            {
                X0 = I16(p + 4), Y0 = I16(p + 6), X1 = I16(p + 8),
                Y1 = I16(p + 10), X2 = I16(p + 12), Y2 = I16(p + 14),
            };
        }

        private TransformedPaint ReadTransform(int p, byte format, Paint child)
        {
            // Each odd-numbered variant adds a variation index after its parameters.
            uint? Index(int field) => (format & 1) != 0 ? U32(field) : null;
            if (format <= 13)
            {
                int matrix = Offset24(p, p + 4);
                return new PaintTransform(format, child, Index(matrix + 24))
                {
                    XX = Fixed(matrix), YX = Fixed(matrix + 4), XY = Fixed(matrix + 8),
                    YY = Fixed(matrix + 12), Dx = Fixed(matrix + 16), Dy = Fixed(matrix + 20),
                };
            }

            if (format <= 15)
            {
                return new PaintTranslate(format, child, Index(p + 8)) { Dx = I16(p + 4), Dy = I16(p + 6) };
            }

            bool centered = format is 18 or 19 or 22 or 23 or 26 or 27 or 30 or 31;
            bool uniform = format is >= 20 and <= 23;
            int center = p + (uniform || format is >= 24 and <= 27 ? 6 : 8);
            short x = centered ? I16(center) : (short)0;
            short y = centered ? I16(center + 2) : (short)0;
            var index = Index(center + (centered ? 4 : 0));
            if (format <= 23)
            {
                return new PaintScale(format, child, index)
                {
                    ScaleX = F2Dot14(p + 4), ScaleY = F2Dot14(p + (uniform ? 4 : 6)), CenterX = x, CenterY = y,
                };
            }

            if (format <= 27)
            {
                return new PaintRotate(format, child, index) { Angle = F2Dot14(p + 4), CenterX = x, CenterY = y };
            }

            return new PaintSkew(format, child, index)
            {
                XSkewAngle = F2Dot14(p + 4), YSkewAngle = F2Dot14(p + 6), CenterX = x, CenterY = y,
            };
        }
    }
}

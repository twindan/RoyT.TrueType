using RoyT.TrueType.IO;
using System.Collections.Generic;
using System.IO;
using static RoyT.TrueType.Tables.Glyf.GlyphComponentFlags;
using static RoyT.TrueType.Tables.Glyf.GlyphPointFlags;

namespace RoyT.TrueType.Tables.Glyf
{
    public sealed class GlyfTable
    {
        private readonly LocaTable loca;
        private readonly byte[] data;

        private GlyfTable(LocaTable loca, byte[] data)
        {
            this.loca = loca;
            this.data = data;
        }

        public static GlyfTable FromReader(FontReader reader, TableRecordEntry entry, LocaTable loca)
        {
            using var bounds = reader.EnterTable(entry);
            if (loca.Offsets.Count == 0) throw new InvalidDataException("Missing final loca offset");
            var length = loca.Offsets[loca.Offsets.Count - 1];
            if (length > entry.Length || length > int.MaxValue)
                throw new InvalidDataException("loca extends beyond glyf");

            return new(loca, reader.ReadBytes((int)length));
        }

        public int GlyphCount => loca.Offsets.Count - 1;

        /// <summary>Decodes a single glyph. Composite references are left unexpanded.</summary>
        public Glyph GetGlyph(int glyphId)
        {
            int length = (int)loca.GetGlyphLength(glyphId);
            if (length == 0) return new();

            using var reader = new FontReader(new MemoryStream(data, (int)loca.Offsets[glyphId], length, false));
            var count = reader.ReadInt16BigEndian();
            var xMin = reader.ReadInt16BigEndian();
            var yMin = reader.ReadInt16BigEndian();
            var xMax = reader.ReadInt16BigEndian();
            var yMax = reader.ReadInt16BigEndian();

            ushort[] ends = [];
            GlyphPoint[] points = [];
            List<GlyphComponent> components = [];
            byte[] instructions = [];
            if (count < 0)
            {
                bool hasInstructions = false;
                GlyphComponent component;
                do
                {
                    component = ReadComponent(reader);
                    components.Add(component);
                    hasInstructions |= (component.Flags & HaveInstructions) != 0;
                } while ((component.Flags & MoreComponents) != 0);

                if (hasInstructions)
                    instructions = reader.ReadBytes(reader.ReadUInt16BigEndian());
            }
            else if (count > 0 || length > 10)
            {
                reader.EnsureAvailable(2 * count + 2);
                ends = new ushort[count];
                for (int i = 0; i < count; i++)
                {
                    ends[i] = reader.ReadUInt16BigEndian();
                    if (i > 0 && ends[i] <= ends[i - 1])
                        throw new InvalidDataException("Invalid glyph contour endpoints");
                }

                instructions = reader.ReadBytes(reader.ReadUInt16BigEndian());
                if (count > 0) points = ReadPoints(reader, ends[count - 1] + 1);
            }

            return new()
            {
                NumberOfContours = count,
                XMin = xMin, YMin = yMin, XMax = xMax, YMax = yMax,
                EndPointsOfContours = ends,
                Points = points,
                Components = components,
                Instructions = instructions,
            };
        }

        private static GlyphPoint[] ReadPoints(FontReader reader, int count)
        {
            var flags = new GlyphPointFlags[count];
            for (int i = 0; i < count;)
            {
                var flag = (GlyphPointFlags)reader.ReadByte();
                int run = (flag & Repeat) != 0 ? reader.ReadByte() + 1 : 1;
                if (run > count - i) throw new InvalidDataException("Invalid glyph flag repeat");
                while (run-- > 0) flags[i++] = flag;
            }

            // The two delta streams are consecutive, not interleaved.
            var points = new GlyphPoint[count];
            int x = 0, y = 0;
            for (int i = 0; i < count; i++)
            {
                x += ReadDelta(reader, flags[i], XShortVector, XSameOrPositive);
                points[i] = new(x, 0, flags[i]);
            }
            for (int i = 0; i < count; i++)
            {
                y += ReadDelta(reader, flags[i], YShortVector, YSameOrPositive);
                points[i] = new(points[i].X, y, flags[i]);
            }
            return points;
        }

        private static int ReadDelta(FontReader reader, GlyphPointFlags flags,
            GlyphPointFlags shortVector, GlyphPointFlags sameOrPositive)
        {
            bool positive = (flags & sameOrPositive) != 0;
            if ((flags & shortVector) == 0) return positive ? 0 : reader.ReadInt16BigEndian();
            return positive ? reader.ReadByte() : -reader.ReadByte();
        }

        private GlyphComponent ReadComponent(FontReader reader)
        {
            var flags = (GlyphComponentFlags)reader.ReadUInt16BigEndian();
            var index = reader.ReadUInt16BigEndian();
            if (index >= GlyphCount) throw new InvalidDataException("Invalid component glyph index");

            bool xy = (flags & ArgumentsAreXYValues) != 0;
            int ReadArgument()
            {
                if ((flags & ArgumentsAreWords) != 0)
                    return xy ? reader.ReadInt16BigEndian() : reader.ReadUInt16BigEndian();
                return xy ? reader.ReadSByte() : reader.ReadByte();
            }

            int arg1 = ReadArgument(), arg2 = ReadArgument();
            float x = 1, y = 1, scale01 = 0, scale10 = 0;
            switch (flags & (HaveScale | HaveXYScale | HaveTwoByTwo))
            {
                case 0: break;
                case HaveScale:
                    x = y = reader.ReadF2Dot14BigEndian();
                    break;
                case HaveXYScale:
                    x = reader.ReadF2Dot14BigEndian();
                    y = reader.ReadF2Dot14BigEndian();
                    break;
                case HaveTwoByTwo:
                    x = reader.ReadF2Dot14BigEndian();
                    scale01 = reader.ReadF2Dot14BigEndian();
                    scale10 = reader.ReadF2Dot14BigEndian();
                    y = reader.ReadF2Dot14BigEndian();
                    break;
                default: throw new InvalidDataException("Conflicting glyph component transforms");
            }

            return new()
            {
                Flags = flags, GlyphIndex = index, Argument1 = arg1, Argument2 = arg2,
                XScale = x, Scale01 = scale01, Scale10 = scale10, YScale = y,
            };
        }
    }
}

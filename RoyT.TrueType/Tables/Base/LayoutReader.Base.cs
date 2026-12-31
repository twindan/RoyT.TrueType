using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Base;
using System;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        internal BaseTable ReadBase()
        {
            if (U16(0) != 1) throw new NotSupportedException("Unsupported BASE version");
            var minor = U16(2);
            return new()
            {
                MajorVersion = 1, MinorVersion = minor,
                HorizontalAxis = Optional(0, 4, ReadAxis),
                VerticalAxis = Optional(0, 6, ReadAxis),
                ItemVariationStore = minor >= 1 ? ReadStore(8) : null,
            };
        }

        private BaselineAxis ReadAxis(int start)
        {
            var tags = Optional(start, start, p => ReadArray(p + 2, U16(p), 4, Tag));
            int list = Offset(start, start + 2);
            return new(tags ?? [], ReadArray(list + 2, U16(list), 6, p =>
            {
                int script = Offset(list, p + 4);
                return new BaseScript(Tag(p), Optional(script, script, ReadBaseValues),
                    Optional(script, script + 2, ReadMinMax),
                    ReadArray(script + 6, U16(script + 4), 6,
                        q => new LanguageExtents(Tag(q), ReadMinMax(Offset(script, q + 4)))));
            }));
        }

        private BaseValues ReadBaseValues(int p) => new(U16(p),
            ReadArray(p + 4, U16(p + 2), 2, q => ReadCoord(Offset(p, q))));

        private MinMax ReadMinMax(int p) => new(Optional(p, p, ReadCoord), Optional(p, p + 2, ReadCoord),
            ReadArray(p + 6, U16(p + 4), 8, q => new FeatureExtents(Tag(q),
                Optional(p, q + 4, ReadCoord), Optional(p, q + 6, ReadCoord))));

        private BaseCoord ReadCoord(int p) => U16(p) switch
        {
            1 => new(1, I16(p + 2)),
            2 => new(2, I16(p + 2), U16(p + 4), U16(p + 6)),
            3 => new(3, I16(p + 2), Device: Optional(p, p + 4, ReadDevice)),
            _ => throw new InvalidDataException("Invalid BASE coordinate format"),
        };
    }
}

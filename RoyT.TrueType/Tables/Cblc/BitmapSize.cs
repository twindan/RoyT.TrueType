using RoyT.TrueType.IO;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cblc
{
    /// <summary>
    /// One bitmap strike, containing glyphs for a specific pixel size.
    /// </summary>
    public sealed class BitmapSize
    {
        internal static BitmapSize FromReader(FontReader reader, long start, long headerSize, long end)
        {
            var offset = reader.ReadUInt32BigEndian();
            var size = reader.ReadUInt32BigEndian();
            var count = reader.ReadUInt32BigEndian();
            long list = start + offset;
            if (offset < headerSize || list + size > end || count * 8L > size || count > 65536)
            {
                throw new InvalidDataException("Invalid CBLC index subtable list");
            }

            reader.ReadUInt32BigEndian(); // colorRef is unused
            var subtables = new IndexSubtable[count];
            var strike = new BitmapSize
            {
                Horizontal = SbitLineMetrics.FromReader(reader),
                Vertical = SbitLineMetrics.FromReader(reader),
                StartGlyphIndex = reader.ReadUInt16BigEndian(),
                EndGlyphIndex = reader.ReadUInt16BigEndian(),
                PpemX = reader.ReadByte(),
                PpemY = reader.ReadByte(),
                BitDepth = reader.ReadByte(),
                Flags = (BitmapSizeFlags)reader.ReadSByte(),
                IndexSubtables = subtables,
            };

            int previous = -1;
            for (int i = 0; i < subtables.Length; i++)
            {
                reader.Seek(list + i * 8);
                var first = reader.ReadUInt16BigEndian();
                var last = reader.ReadUInt16BigEndian();
                var relative = reader.ReadUInt32BigEndian();
                if (first <= previous || first > last || first < strike.StartGlyphIndex || last > strike.EndGlyphIndex ||
                    relative < count * 8L || relative + 8L > size)
                {
                    throw new InvalidDataException("Invalid CBLC glyph range or index offset");
                }

                reader.Seek(list + relative);
                subtables[i] = IndexSubtable.FromReader(reader, first, last, list + size);
                previous = last;
            }

            return strike;
        }

        public required SbitLineMetrics Horizontal { get; init; }
        public required SbitLineMetrics Vertical { get; init; }
        public ushort StartGlyphIndex { get; init; }
        public ushort EndGlyphIndex { get; init; }
        public byte PpemX { get; init; }
        public byte PpemY { get; init; }
        public byte BitDepth { get; init; }
        public BitmapSizeFlags Flags { get; init; }
        public IReadOnlyList<IndexSubtable> IndexSubtables { get; init; } = [];
    }
}

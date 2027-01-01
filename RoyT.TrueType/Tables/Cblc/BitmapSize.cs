using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cblc
{
    /// <summary>
    /// One bitmap strike, containing glyphs for a specific pixel size.
    /// </summary>
    public sealed class BitmapSize
    {
        internal static BitmapSize[] ReadStrikes(FontReader reader, TableRecordEntry entry,
            TrueTypeFontOpenFlags flags = TrueTypeFontOpenFlags.None)
        {
            long start = entry.Offset;
            long end = start + entry.Length;
            uint count = reader.ReadUInt32BigEndian();
            long headerSize = 8 + 48L * count;
            if (headerSize > entry.Length)
            {
                throw new InvalidDataException("Truncated bitmap sizes");
            }

            var strikes = new BitmapSize[count];
            for (int i = 0; i < strikes.Length; i++)
            {
                reader.Seek(start + 8 + 48L * i);
                strikes[i] = FromReader(reader, start, headerSize, end, entry.Tag == TrueTypeTableNames.EBLC,
                    (flags & TrueTypeFontOpenFlags.Strict) != 0);
            }

            return strikes;
        }

        private static BitmapSize FromReader(FontReader reader, long start, long headerSize, long end, bool embedded, bool strict)
        {
            var offset = reader.ReadUInt32BigEndian();
            var size = reader.ReadUInt32BigEndian();
            var count = reader.ReadUInt32BigEndian();
            long list = start + offset;
            if (offset < headerSize || list + size > end || count * 8L > size || count > 65536)
            {
                throw new InvalidDataException("Invalid bitmap index subtable list");
            }

            reader.ReadUInt32BigEndian(); // colorRef is unused
            var subtables = new IndexSubtable[count];
            var horizontal = SbitLineMetrics.FromReader(reader);
            var vertical = SbitLineMetrics.FromReader(reader);
            var startGlyph = reader.ReadUInt16BigEndian();
            var endGlyph = reader.ReadUInt16BigEndian();
            var ppemX = reader.ReadByte();
            var ppemY = reader.ReadByte();
            var bitDepth = reader.ReadByte();
            var flags = (BitmapSizeFlags)reader.ReadSByte();

            reader.Seek(list);
            var records = new (ushort First, ushort Last, uint Offset)[count];
            uint firstOffset = uint.MaxValue;
            for (int i = 0; i < records.Length; i++)
            {
                var first = reader.ReadUInt16BigEndian();
                var last = reader.ReadUInt16BigEndian();
                var relative = reader.ReadUInt32BigEndian();
                if (first > last || last > endGlyph || relative < count * 8L)
                    throw new InvalidDataException("Invalid bitmap glyph range or index offset");

                records[i] = (first, last, relative);
                firstOffset = Math.Min(firstOffset, relative);
            }

            // MingLiU groups the lists before all subtables and reports a size
            // for the separate subtable block. Keep both within the EBLC bounds.
            long indexEnd = list + size;
            if (embedded && count != 0 && firstOffset > count * 8L)
                indexEnd = Math.Min(end, list + firstOffset + size);

            // uMing reports the start of the first stored range rather than the
            // lowest glyph ID. Include lower ranges in bitmap lookup after sorting.
            bool useLowestGlyph = embedded && !strict && count > 0 && records[0].First == startGlyph;
            // Batang has disjoint EBLC ranges in storage order instead of glyph order.
            if (embedded)
                Array.Sort(records, (a, b) => a.First.CompareTo(b.First));
            if (useLowestGlyph)
                startGlyph = records[0].First;
            for (int i = 0; i < records.Length; i++)
            {
                var (first, last, relative) = records[i];
                if (first < startGlyph)
                    throw new InvalidDataException("Bitmap glyph range starts below the strike minimum");
                if (i > 0)
                {
                    // FireflySung repeats one boundary glyph in adjacent EBLC ranges.
                    // Bitmap lookup uses the first available image for that glyph.
                    var previous = records[i - 1];
                    bool sharedBoundary = embedded && previous.First < first && first == previous.Last && first < last;
                    if (first <= previous.Last && !sharedBoundary)
                        throw new InvalidDataException("Invalid bitmap glyph range order or overlap");
                }
                if (list + relative + 8 > indexEnd)
                    throw new InvalidDataException("Invalid bitmap index offset");

                reader.Seek(list + relative);
                subtables[i] = IndexSubtable.FromReader(reader, first, last, indexEnd);
            }

            return new BitmapSize
            {
                Horizontal = horizontal,
                Vertical = vertical,
                StartGlyphIndex = startGlyph,
                EndGlyphIndex = endGlyph,
                PpemX = ppemX,
                PpemY = ppemY,
                BitDepth = bitDepth,
                Flags = flags,
                IndexSubtables = subtables,
            };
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

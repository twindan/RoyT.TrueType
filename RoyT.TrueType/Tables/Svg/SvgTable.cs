using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RoyT.TrueType.Tables.Svg
{
    /// <summary>
    /// Scalable Vector Graphics Table
    /// </summary>
    public sealed class SvgTable
    {
        public static SvgTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            long start = entry.Offset;
            long end = start + entry.Length;
            if (entry.Length < 10)
            {
                throw new InvalidDataException("Invalid SVG table length");
            }

            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt16BigEndian();
            if (version != 0)
            {
                return Empty;
            }

            var listOffset = reader.ReadUInt32BigEndian();
            reader.ReadUInt32BigEndian(); // Reserved
            long listStart = start + listOffset;
            if (listOffset < 10 || listStart + 2 > end)
            {
                throw new InvalidDataException("Invalid SVG document list offset");
            }

            reader.Seek(listStart);
            var count = reader.ReadUInt16BigEndian();
            int listSize = 2 + 12 * count;
            if (count == 0 || listStart + listSize > end || end - listStart > int.MaxValue)
            {
                throw new InvalidDataException("Invalid SVG document list length");
            }

            // Keep one copy of the encoded payload after the font stream closes.
            reader.Seek(listStart + listSize);
            var payload = reader.ReadBytes((int)(end - reader.Position));
            reader.Seek(listStart + 2);
            var records = new SvgDocumentRecord[count];
            var documents = new Dictionary<(uint Offset, uint Length), Lazy<string>>();
            for (int i = 0; i < count; i++)
            {
                var first = reader.ReadUInt16BigEndian();
                var last = reader.ReadUInt16BigEndian();
                var offset = reader.ReadUInt32BigEndian();
                var length = reader.ReadUInt32BigEndian();
                if (first > last || (i > 0 && first <= records[i - 1].EndGlyphId))
                {
                    throw new InvalidDataException("Invalid SVG glyph range");
                }

                if (offset < listSize || length == 0 || listStart + offset + length > end)
                {
                    throw new InvalidDataException("Invalid SVG document offset or length");
                }

                // Disjoint glyph ranges may reference the same document.
                int index = (int)offset - listSize;
                bool compressed = length >= 3 && payload[index] == 0x1f &&
                    payload[index + 1] == 0x8b && payload[index + 2] == 0x08;
                if (!documents.TryGetValue((offset, length), out var document))
                {
                    document = new Lazy<string>(() => SvgDocumentRecord.Decode(payload, index, (int)length, compressed));
                    documents.Add((offset, length), document);
                }

                records[i] = new SvgDocumentRecord(document)
                {
                    StartGlyphId = first,
                    EndGlyphId = last,
                    SvgDocOffset = offset,
                    SvgDocLength = length,
                    IsCompressed = compressed,
                };
            }

            return new() { Version = version, SvgDocumentListOffset = listOffset, DocumentRecords = records };
        }

        public static SvgTable Empty { get; } = new();
        public ushort Version { get; init; }
        public uint SvgDocumentListOffset { get; init; }
        public IReadOnlyList<SvgDocumentRecord> DocumentRecords { get; init; } = Array.Empty<SvgDocumentRecord>();

        /// <summary>
        /// Gets the complete SVG document containing the requested glyph, if present.
        /// </summary>
        public bool TryGetDocument(ushort glyphId, [NotNullWhen(true)] out string? document)
        {
            int low = 0;
            int high = DocumentRecords.Count - 1;
            while (low <= high)
            {
                int middle = low + (high - low) / 2;
                var record = DocumentRecords[middle];
                if (glyphId < record.StartGlyphId)
                {
                    high = middle - 1;
                }
                else if (glyphId > record.EndGlyphId)
                {
                    low = middle + 1;
                }
                else
                {
                    document = record.Document;
                    return true;
                }
            }

            document = null;
            return false;
        }
    }
}

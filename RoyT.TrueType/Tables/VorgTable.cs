using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables
{
    public sealed class VorgTable
    {
        public static VorgTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 1) throw new NotSupportedException($"Unsupported VORG version {major}.{minor}");

            var defaultY = reader.ReadInt16BigEndian();
            var count = reader.ReadUInt16BigEndian();
            reader.EnsureAvailable(4 * count);
            var metrics = new VertOriginYMetric[count];
            for (int i = 0; i < count; i++)
            {
                var glyph = reader.ReadUInt16BigEndian();
                if (i > 0 && glyph <= metrics[i - 1].GlyphIndex)
                    throw new InvalidDataException("Unordered VORG glyph indices");
                metrics[i] = new() { GlyphIndex = glyph, VertOriginY = reader.ReadInt16BigEndian() };
            }
            return new()
            {
                MajorVersion = major,
                MinorVersion = minor,
                DefaultVertOriginY = defaultY,
                VertOriginYMetrics = metrics,
            };
        }

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public short DefaultVertOriginY { get; init; }
        public IReadOnlyList<VertOriginYMetric> VertOriginYMetrics { get; init; } = [];

        public short GetVertOriginY(ushort glyphId)
        {
            int low = 0, high = VertOriginYMetrics.Count - 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                var metric = VertOriginYMetrics[mid];
                if (metric.GlyphIndex == glyphId) return metric.VertOriginY;
                if (metric.GlyphIndex < glyphId) low = mid + 1;
                else high = mid - 1;
            }
            return DefaultVertOriginY;
        }
    }

    public sealed class VertOriginYMetric
    {
        public ushort GlyphIndex { get; init; }
        public short VertOriginY { get; init; }
    }
}

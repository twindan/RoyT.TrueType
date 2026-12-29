using RoyT.TrueType.IO;
using System.IO;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Hmtx
{
    /// <summary>
    /// Horizontal Metrics Table
    /// </summary>
    public sealed class HmtxTable
    {
        public static HmtxTable FromReader(FontReader reader, TableRecordEntry entry, int metricsCount, int glyphCount)
        {
            reader.Seek(entry.Offset);

            int leftSideBearingCount = glyphCount - metricsCount;
            // Some fonts include surplus records. Only read the counts from hhea and maxp.
            var expected = 4L * metricsCount + 2L * leftSideBearingCount;
            if (metricsCount < 0 || leftSideBearingCount < 0 || entry.Length < expected ||
                reader.BaseStream.Length - entry.Offset < expected)
            {
                throw new InvalidDataException("Invalid hmtx counts or truncated metrics");
            }

            List<LongHorMetric> hmetrics = new(metricsCount);
            for (int i = 0; i < metricsCount; i++)
            {
                hmetrics.Add(LongHorMetric.FromReader(reader));
            }

            List<short> leftSideBearings = new(leftSideBearingCount);
            for (int i = 0; i < leftSideBearingCount; i++)
            {
                leftSideBearings.Add(reader.ReadInt16BigEndian());
            }

            return new()
            {
                HMetrics = hmetrics,
                LeftSideBearings = leftSideBearings,
            };
        }

        public static HmtxTable Empty => new()
        {
            HMetrics = new List<LongHorMetric>()
        };

        /// <summary>
        /// Paired advance width and left side bearing values for each glyph. Records are indexed by glyph ID.
        /// </summary>
        public IReadOnlyList<LongHorMetric> HMetrics { get; init; }

        /// <summary>
        /// Left side bearings for remaining glyphs, which share the last advance width.
        /// </summary>
        public IReadOnlyList<short> LeftSideBearings { get; init; }
    }
}

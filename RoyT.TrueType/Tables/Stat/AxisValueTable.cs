using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Stat
{
    public sealed class AxisValueTable
    {
        internal static AxisValueTable? FromReader(FontReader reader, ushort axisCount, long end)
        {
            var format = reader.ReadUInt16BigEndian();
            if (format < 1 || format > 4)
            {
                return null; // Skip unrecognized formats using the next offset.
            }

            if (reader.Position + 6 > end)
            {
                throw new InvalidDataException("Truncated STAT axis value header");
            }

            var indexOrCount = reader.ReadUInt16BigEndian();
            var table = new AxisValueTable
            {
                Format = format,
                Flags = (AxisValueFlags)reader.ReadUInt16BigEndian(),
                ValueNameId = reader.ReadUInt16BigEndian(),
            };

            if (format == 4)
            {
                if (indexOrCount == 0 || indexOrCount > axisCount || reader.Position + 6 * indexOrCount > end)
                {
                    throw new InvalidDataException("Invalid STAT axis value count");
                }

                List<AxisValue> values = new(indexOrCount);
                for (int i = 0; i < indexOrCount; i++)
                {
                    var index = reader.ReadUInt16BigEndian();
                    if (index >= axisCount)
                    {
                        throw new InvalidDataException("Invalid STAT axis index");
                    }

                    values.Add(new AxisValue { AxisIndex = index, Value = reader.ReadFixedBigEndian() });
                }

                table.AxisValues = values;
                return table;
            }

            int size = format == 2 ? 12 : format == 3 ? 8 : 4;
            if (indexOrCount >= axisCount || reader.Position + size > end)
            {
                throw new InvalidDataException("Invalid STAT axis index or value length");
            }

            table.AxisIndex = indexOrCount;
            if (format == 2)
            {
                table.NominalValue = reader.ReadFixedBigEndian();
                var min = reader.ReadUInt32BigEndian();
                var max = reader.ReadUInt32BigEndian();
                table.RangeMinValue = min == 0x80000000 ? float.NegativeInfinity : unchecked((int)min) / 65536f;
                table.RangeMaxValue = max == 0x7fffffff ? float.PositiveInfinity : unchecked((int)max) / 65536f;
            }
            else
            {
                table.Value = reader.ReadFixedBigEndian();
                if (format == 3)
                {
                    table.LinkedValue = reader.ReadFixedBigEndian();
                }
            }

            return table;
        }

        public ushort Format { get; init; }
        public AxisValueFlags Flags { get; init; }
        public ushort ValueNameId { get; init; }
        public bool IsOlderSiblingFontAttribute => (Flags & AxisValueFlags.OlderSiblingFontAttribute) != 0;
        public bool IsElidableAxisValueName => (Flags & AxisValueFlags.ElidableAxisValueName) != 0;

        /// <summary>
        /// Index into StatTable.DesignAxes for formats 1 through 3.
        /// </summary>
        public ushort? AxisIndex { get; private set; }
        public float? Value { get; private set; }
        public float? LinkedValue { get; private set; }
        public float? NominalValue { get; private set; }
        public float? RangeMinValue { get; private set; }
        public float? RangeMaxValue { get; private set; }

        /// <summary>
        /// Combination of axis values named by a format 4 table.
        /// </summary>
        public IReadOnlyList<AxisValue> AxisValues { get; private set; } = Array.Empty<AxisValue>();
    }
}

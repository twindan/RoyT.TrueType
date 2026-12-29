using RoyT.TrueType.IO;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Avar
{
    public sealed class SegmentMap
    {
        internal static SegmentMap FromReader(FontReader reader, long end)
        {
            if (reader.Position + 2 > end)
            {
                throw new InvalidDataException("Missing avar segment map");
            }

            var count = reader.ReadUInt16BigEndian();
            if (reader.Position + 4 * count > end)
            {
                throw new InvalidDataException("Truncated avar segment map");
            }

            var maps = new AxisValueMap[count];
            bool valid = true;
            bool hasOrigin = false;
            for (int i = 0; i < count; i++)
            {
                var from = reader.ReadF2Dot14BigEndian();
                var to = reader.ReadF2Dot14BigEndian();
                maps[i] = new AxisValueMap { FromCoordinate = from, ToCoordinate = to };
                hasOrigin |= from == 0 && to == 0;
                if (i > 0 && (from <= maps[i - 1].FromCoordinate || to < maps[i - 1].ToCoordinate))
                {
                    valid = false;
                }
            }

            return new()
            {
                AxisValueMaps = maps,
                IsValid = valid && hasOrigin && count >= 3 &&
                    maps[0].FromCoordinate == -1 && maps[0].ToCoordinate == -1 &&
                    maps[count - 1].FromCoordinate == 1 && maps[count - 1].ToCoordinate == 1,
            };
        }

        public IReadOnlyList<AxisValueMap> AxisValueMaps { get; init; } = [];
        private bool IsValid { get; init; }

        /// <summary>
        /// Applies piecewise linear interpolation to a normalized coordinate.
        /// Empty maps and maps missing required anchors leave the coordinate unchanged.
        /// </summary>
        public float Map(float coordinate)
        {
            if (!IsValid || coordinate <= -1 || coordinate >= 1)
            {
                return coordinate;
            }

            for (int i = 1; i < AxisValueMaps.Count; i++)
            {
                var right = AxisValueMaps[i];
                if (coordinate <= right.FromCoordinate)
                {
                    var left = AxisValueMaps[i - 1];
                    var fraction = (coordinate - left.FromCoordinate) / (right.FromCoordinate - left.FromCoordinate);
                    return left.ToCoordinate + fraction * (right.ToCoordinate - left.ToCoordinate);
                }
            }

            return coordinate;
        }
    }
}

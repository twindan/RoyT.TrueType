using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Variations
{
    public sealed class ItemVariationStore
    {
        internal static ItemVariationStore FromReader(FontReader reader, long start, long end)
        {
            if (start + 8 > end)
            {
                throw new InvalidDataException("Truncated item variation store");
            }

            reader.Seek(start);
            var format = reader.ReadUInt16BigEndian();
            var regionOffset = reader.ReadUInt32BigEndian();
            var count = reader.ReadUInt16BigEndian();
            int headerSize = 8 + 4 * count;
            if (format != 1 || regionOffset < headerSize || start + regionOffset + 4 > end)
            {
                throw new InvalidDataException("Invalid item variation store header");
            }

            var offsets = new uint[count];
            for (int i = 0; i < count; i++)
            {
                offsets[i] = reader.ReadUInt32BigEndian();
            }

            reader.Seek(start + regionOffset);
            var axisCount = reader.ReadUInt16BigEndian();
            var regionCount = reader.ReadUInt16BigEndian();
            if (regionCount >= 32768 || reader.Position + 6L * axisCount * regionCount > end)
            {
                throw new InvalidDataException("Invalid variation region list");
            }

            var regions = new RegionAxisCoordinates[regionCount][];
            for (int i = 0; i < regionCount; i++)
            {
                var axes = new RegionAxisCoordinates[axisCount];
                for (int j = 0; j < axisCount; j++)
                {
                    axes[j] = RegionAxisCoordinates.FromReader(reader);
                }

                regions[i] = axes;
            }

            var data = new ItemVariationData[count];
            var byOffset = new Dictionary<uint, ItemVariationData>();
            for (int i = 0; i < count; i++)
            {
                var offset = offsets[i];
                if (offset == 0)
                {
                    continue;
                }

                if (offset < headerSize || start + offset + 6 > end)
                {
                    throw new InvalidDataException("Invalid item variation data offset");
                }

                if (!byOffset.TryGetValue(offset, out var subtable))
                {
                    reader.Seek(start + offset);
                    subtable = Variations.ItemVariationData.FromReader(reader, end, regionCount);
                    byOffset.Add(offset, subtable);
                }

                data[i] = subtable;
            }

            return new() { Format = format, AxisCount = axisCount, Regions = regions, ItemVariationData = data };
        }

        public static ItemVariationStore Empty { get; } = new()
        {
            Regions = Array.Empty<IReadOnlyList<RegionAxisCoordinates>>(),
            ItemVariationData = Array.Empty<ItemVariationData>(),
        };

        public ushort Format { get; init; }
        public ushort AxisCount { get; init; }
        public IReadOnlyList<IReadOnlyList<RegionAxisCoordinates>> Regions { get; init; }

        /// <summary>
        /// Subtables indexed by outer index. A null offset has no variation data.
        /// </summary>
        public IReadOnlyList<ItemVariationData> ItemVariationData { get; init; }

        /// <summary>
        /// Returns the unrounded adjustment for normalized coordinates in fvar axis order.
        /// </summary>
        public float GetDelta(DeltaSetIndex index, IReadOnlyList<float> normalizedCoordinates)
        {
            if (index.IsNone || index.OuterIndex >= ItemVariationData.Count)
            {
                return 0;
            }

            var data = ItemVariationData[index.OuterIndex];
            if (data == null || index.InnerIndex >= data.DeltaSets.Count)
            {
                return 0;
            }

            if (normalizedCoordinates.Count != AxisCount)
            {
                throw new ArgumentException("Expected one normalized coordinate per axis", nameof(normalizedCoordinates));
            }

            var row = data.DeltaSets[index.InnerIndex];
            float delta = 0;
            for (int i = 0; i < row.Count; i++)
            {
                var region = Regions[data.RegionIndexes[i]];
                float scalar = 1;
                for (int j = 0; j < AxisCount; j++)
                {
                    scalar *= region[j].GetScalar(normalizedCoordinates[j]);
                }

                delta += scalar * row[i];
            }

            return delta;
        }
    }
}

using RoyT.TrueType.IO;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Variations
{
    public sealed class ItemVariationData
    {
        internal static ItemVariationData FromReader(FontReader reader, long end, int regionCount)
        {
            if (reader.Position + 6 > end)
            {
                throw new InvalidDataException("Truncated item variation data header");
            }

            var itemCount = reader.ReadUInt16BigEndian();
            var wordDeltaCount = reader.ReadUInt16BigEndian();
            var columnCount = reader.ReadUInt16BigEndian();
            bool longWords = (wordDeltaCount & 0x8000) != 0;
            int wordCount = wordDeltaCount & 0x7fff;
            int rowSize = (columnCount + wordCount) * (longWords ? 2 : 1);
            if (wordCount > columnCount || reader.Position + 2 * columnCount + (long)itemCount * rowSize > end)
            {
                throw new InvalidDataException("Invalid item variation data dimensions");
            }

            var indices = new ushort[columnCount];
            for (int i = 0; i < columnCount; i++)
            {
                indices[i] = reader.ReadUInt16BigEndian();
                if (indices[i] >= regionCount)
                {
                    throw new InvalidDataException("Invalid variation region index");
                }
            }

            var rows = new int[itemCount][];
            for (int i = 0; i < itemCount; i++)
            {
                var row = new int[columnCount];
                for (int j = 0; j < columnCount; j++)
                {
                    if (longWords)
                    {
                        row[j] = j < wordCount ? unchecked((int)reader.ReadUInt32BigEndian()) : reader.ReadInt16BigEndian();
                    }
                    else
                    {
                        row[j] = j < wordCount ? reader.ReadInt16BigEndian() : reader.ReadSByte();
                    }
                }

                rows[i] = row;
            }

            return new() { RegionIndexes = indices, DeltaSets = rows };
        }

        public IReadOnlyList<ushort> RegionIndexes { get; init; } = [];
        public IReadOnlyList<IReadOnlyList<int>> DeltaSets { get; init; } = [];
    }
}

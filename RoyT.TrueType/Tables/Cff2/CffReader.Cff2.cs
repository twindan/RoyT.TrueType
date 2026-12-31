using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cff2;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cff
{
    internal sealed partial class CffReader
    {
        private ItemVariationStore? variationStore;

        internal Cff2Table ReadCff2(ushort? glyphCount)
        {
            using var reader = new FontReader(new MemoryStream(data, false));
            var major = reader.ReadByte();
            var minor = reader.ReadByte();
            if (major != 2 || minor != 0)
                throw new NotSupportedException($"Unsupported CFF2 version {major}.{minor}");
            var size = reader.ReadByte();
            if (size != 5) throw new InvalidDataException("Invalid CFF2 header size");
            var topSize = reader.ReadUInt16BigEndian();
            var top = ReadDict(size, topSize);
            reader.Seek(size + topSize);
            var globals = ReadIndex(reader);
            long firstOffset = reader.Position;

            void SeekTo(CffOperator op)
            {
                int offset = Integer(top, op);
                if (offset < firstOffset || offset >= data.Length)
                    throw new InvalidDataException($"Invalid CFF2 {op} offset");
                reader.Seek(offset);
            }

            SeekTo(CffOperator.CharStrings);
            var programs = ReadIndex(reader, ushort.MaxValue);
            if (programs.Length == 0 || (glyphCount.HasValue && programs.Length != glyphCount))
                throw new InvalidDataException("Invalid CFF2 glyph count");

            if (top.ContainsKey(CffOperator.VariationStore))
            {
                SeekTo(CffOperator.VariationStore);
                var length = reader.ReadUInt16BigEndian();
                long end = length == ushort.MaxValue ? data.Length : reader.Position + length;
                if (end > data.Length) throw new InvalidDataException("Truncated CFF2 variation store");
                variationStore = ItemVariationStore.FromReader(reader, reader.Position, end);
            }

            SeekTo(CffOperator.FDArray);
            var array = ReadIndex(reader, ushort.MaxValue + 1);
            if (array.Length == 0) throw new InvalidDataException("Empty CFF2 font dictionary index");
            var fonts = Array.ConvertAll(array, ReadFontDictionary);
            ushort[] select = [];
            if (top.ContainsKey(CffOperator.FDSelect))
            {
                SeekTo(CffOperator.FDSelect);
                select = ReadFDSelect(reader, programs.Length, fonts.Length);
            }
            else if (fonts.Length > 1)
                throw new InvalidDataException("Missing CFF2 FDSelect");

            return new()
            {
                MajorVersion = major,
                MinorVersion = minor,
                HeaderSize = size,
                TopDictSize = topSize,
                TopDictionary = top,
                GlobalSubroutines = globals,
                CharStrings = programs,
                FontDictionaries = fonts,
                FDSelect = select,
                VariationStore = variationStore,
            };
        }

        private int GetRegionCount(int index)
        {
            if (variationStore == null || index >= variationStore.ItemVariationData.Count ||
                variationStore.ItemVariationData[index] is not { } item)
                throw new InvalidDataException("Invalid CFF2 variation data index");
            return item.RegionIndexes.Count;
        }

        // Blend leaves the defaults on the stack. Keep the deltas separately for the
        // next DICT operator, which may consume several groups of blended operands.
        private void ReadBlend(List<double> operands, int vsIndex, List<CffBlend> blends)
        {
            int regions = GetRegionCount(vsIndex);
            int n = operands.Count == 0 ? 0 : NonNegativeInteger(operands[operands.Count - 1]);
            if (n == 0 || n > (operands.Count - 1) / (regions + 1))
                throw new InvalidDataException("Invalid CFF2 blend operand count");

            int firstDelta = operands.Count - 1 - n * regions;
            for (int i = 0; i < n; i++)
            {
                var deltas = operands.GetRange(firstDelta + i * regions, regions);
                blends.Add(new(CffOperator.Blend, firstDelta - n + i, vsIndex, deltas));
            }
            operands.RemoveRange(firstDelta, operands.Count - firstDelta);
        }
    }
}

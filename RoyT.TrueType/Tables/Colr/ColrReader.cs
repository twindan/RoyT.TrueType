using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Colr
{
    // All offsets are resolved inside the COLR buffer, relative to the structure that owns them.
    internal sealed partial class ColrReader(byte[] data)
    {
        private readonly Dictionary<ushort, int> roots = new();
        private int[] layerOffsets = [];
        private int headerSize;

        private void Require(int position, long size)
        {
            if (position < 0 || position + size > data.Length)
            {
                throw new InvalidDataException("Truncated COLR data");
            }
        }

        private byte U8(int position)
        {
            Require(position, 1);
            return data[position];
        }

        private ushort U16(int position)
        {
            Require(position, 2);
            return (ushort)((data[position] << 8) | data[position + 1]);
        }

        private short I16(int position) => unchecked((short)U16(position));
        private uint U32(int position) => ((uint)U16(position) << 16) | U16(position + 2);
        private float F2Dot14(int position) => I16(position) / 16384f;
        private float Fixed(int position) => unchecked((int)U32(position)) / 65536f;

        private int Offset(int origin, uint relative)
        {
            long position = origin + (long)relative;
            if (relative == 0 || position < headerSize || position >= data.Length)
            {
                throw new InvalidDataException("Invalid COLR offset");
            }

            return (int)position;
        }

        private int Offset24(int origin, int field) =>
            Offset(origin, ((uint)U8(field) << 16) | U16(field + 1));

        private int OptionalOffset(int field) => U32(field) == 0 ? 0 : Offset(0, U32(field));

        private int Count(int position, int stride)
        {
            var count = U32(position);
            Require(position + 4, (long)stride * count);
            return (int)count;
        }

        internal ColrTable ReadTable()
        {
            var version = U16(0);
            if (version > 1)
            {
                throw new NotSupportedException($"Unsupported COLR version {version}");
            }

            headerSize = version == 0 ? 14 : 34;
            Require(0, headerSize);
            var layers = ReadLayers();
            var records = ReadBaseGlyphs(layers.Length);
            if (version == 0)
            {
                return new() { Version = version, BaseGlyphRecords = records, LayerRecords = layers };
            }

            int baseList = Offset(0, U32(14));
            int layerList = OptionalOffset(18);
            int clipList = OptionalOffset(22);
            int map = OptionalOffset(26);
            int store = OptionalOffset(30);
            int count = Count(baseList, 6);
            int previous = -1;
            for (int i = 0; i < count; i++)
            {
                int p = baseList + 4 + 6 * i;
                ushort id = U16(p);
                if (id <= previous)
                {
                    throw new InvalidDataException("Unsorted COLR base glyph paint records");
                }

                roots.Add(id, Offset(baseList, U32(p + 2)));
                previous = id;
            }

            if (layerList != 0)
            {
                layerOffsets = new int[Count(layerList, 4)];
                for (int i = 0; i < layerOffsets.Length; i++)
                {
                    layerOffsets[i] = Offset(layerList, U32(layerList + 4 + i * 4));
                }
            }

            var basePaints = new BaseGlyphPaintRecord[count];
            for (int i = 0; i < count; i++)
            {
                ushort id = U16(baseList + 4 + 6 * i);
                basePaints[i] = new(id, ReadPaint(roots[id]));
            }

            using var reader = new FontReader(new MemoryStream(data, false));
            reader.Seek(map);
            return new()
            {
                Version = version,
                BaseGlyphRecords = records,
                LayerRecords = layers,
                BaseGlyphPaintRecords = basePaints,
                LayerList = Array.ConvertAll(layerOffsets, ReadPaint),
                Clips = clipList == 0 ? [] : ReadClips(clipList),
                VarIndexMap = map == 0 ? null : DeltaSetIndexMap.FromReader(reader, data.Length, allowLongCount: true),
                ItemVariationStore = store == 0 ? null : ItemVariationStore.FromReader(reader, store, data.Length),
            };
        }

        private LayerRecord[] ReadLayers()
        {
            int count = U16(12);
            if (count == 0)
            {
                return [];
            }

            int start = Offset(0, U32(8));
            Require(start, count * 4);
            var records = new LayerRecord[count];
            for (int i = 0; i < count; i++)
            {
                int p = start + i * 4;
                records[i] = new(U16(p), U16(p + 2));
            }

            return records;
        }

        private BaseGlyphRecord[] ReadBaseGlyphs(int layerCount)
        {
            int count = U16(2);
            if (count == 0)
            {
                return [];
            }

            int start = Offset(0, U32(4));
            Require(start, count * 6);
            var records = new BaseGlyphRecord[count];
            for (int i = 0; i < count; i++)
            {
                int p = start + i * 6;
                var record = new BaseGlyphRecord(U16(p), U16(p + 2), U16(p + 4));
                if ((i > 0 && record.GlyphId <= records[i - 1].GlyphId) ||
                    record.FirstLayerIndex + record.NumLayers > layerCount)
                {
                    throw new InvalidDataException("Invalid COLR base glyph record");
                }

                records[i] = record;
            }

            return records;
        }

        private ClipRecord[] ReadClips(int start)
        {
            if (U8(start) != 1)
            {
                throw new NotSupportedException("Unsupported COLR clip list format");
            }

            int count = Count(start + 1, 7);
            var clips = new ClipRecord[count];
            for (int i = 0; i < count; i++)
            {
                int p = start + 5 + 7 * i;
                ushort first = U16(p), last = U16(p + 2);
                if (first > last || (i > 0 && first <= clips[i - 1].EndGlyphId))
                {
                    throw new InvalidDataException("Invalid COLR clip range");
                }

                int box = Offset24(start, p + 4);
                var format = U8(box);
                if (format != 1 && format != 2)
                {
                    throw new NotSupportedException("Unsupported COLR clip box format");
                }

                clips[i] = new(first, last, new ClipBox(format, I16(box + 1), I16(box + 3),
                    I16(box + 5), I16(box + 7), format == 2 ? U32(box + 9) : null));
            }

            return clips;
        }
    }
}

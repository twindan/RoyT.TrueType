using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        private bool Strict { get; init; }

        internal static LayoutReader FromReader(FontReader reader, TableRecordEntry entry,
            TrueTypeFontOpenFlags flags = TrueTypeFontOpenFlags.None)
        {
            using var bounds = reader.EnterTable(entry);
            if (entry.Length > int.MaxValue)
                throw new InvalidDataException("Layout table too large");
            return new LayoutReader(reader.ReadBytes((int)entry.Length))
            {
                Strict = (flags & TrueTypeFontOpenFlags.Strict) != 0,
            };
        }

        private short I16(int position) => unchecked((short)U16(position));

        private T? Optional<T>(int origin, int field, Func<int, T> read) where T : class
            => U16(field) == 0 ? null : read(Offset(origin, field));

        private ItemVariationStore? ReadStore(int field)
        {
            if (U32(field) == 0) return null;
            using var reader = new FontReader(new MemoryStream(data, false));
            return ItemVariationStore.FromReader(reader, Offset(0, field, true), data.Length);
        }

        private readonly Dictionary<int, DeviceTable> devices = new();

        private DeviceTable ReadDevice(int start)
        {
            if (devices.TryGetValue(start, out var cached)) return cached;
            var first = U16(start);
            var last = U16(start + 2);
            var format = U16(start + 4);
            if (format == 0x8000)
                return devices[start] = new() { VariationIndex = new DeltaSetIndex(first, last) };

            if (format < 1 || format > 3 || first > last)
                throw new InvalidDataException("Invalid layout device table");
            int bits = 1 << format;
            int perWord = 16 / bits;
            int count = last - first + 1;
            Require(start + 6, 2 * ((count + perWord - 1) / perWord));
            var deltas = new sbyte[count];
            for (int i = 0; i < count; i++)
            {
                int word = U16(start + 6 + 2 * (i / perWord));
                // Signed packed values begin at the most significant bit.
                deltas[i] = (sbyte)((word << (16 + i % perWord * bits)) >> (32 - bits));
            }
            return devices[start] = new() { StartSize = first, EndSize = last, Deltas = deltas };
        }
    }
}

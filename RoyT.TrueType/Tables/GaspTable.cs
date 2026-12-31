using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables
{
    public sealed class GaspTable
    {
        public static GaspTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt16BigEndian();
            if (version > 1) throw new NotSupportedException($"Unsupported gasp version {version}");

            var count = reader.ReadUInt16BigEndian();
            reader.EnsureAvailable(4 * count);
            var ranges = new GaspRange[count];
            for (int i = 0; i < count; i++)
            {
                var max = reader.ReadUInt16BigEndian();
                if (i > 0 && max <= ranges[i - 1].RangeMaxPpem)
                    throw new InvalidDataException("Unordered gasp ranges");
                ranges[i] = new() { RangeMaxPpem = max, RangeGaspBehavior = (GaspBehavior)reader.ReadUInt16BigEndian() };
            }
            return new() { Version = version, Ranges = ranges };
        }

        public ushort Version { get; init; }
        public IReadOnlyList<GaspRange> Ranges { get; init; } = [];

        public GaspBehavior GetBehavior(ushort ppem)
        {
            foreach (var range in Ranges)
                if (ppem <= range.RangeMaxPpem) return range.RangeGaspBehavior;
            return GaspBehavior.None;
        }
    }

    public sealed class GaspRange
    {
        public ushort RangeMaxPpem { get; init; }
        public GaspBehavior RangeGaspBehavior { get; init; }
    }

    [Flags]
    public enum GaspBehavior : ushort
    {
        None = 0,
        GridFit = 1 << 0,
        DoGray = 1 << 1,
        SymmetricGridFit = 1 << 2,
        SymmetricSmoothing = 1 << 3,
    }
}

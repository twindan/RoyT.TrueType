using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Vdmx
{
    public sealed class VdmxTable
    {
        public static VdmxTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt16BigEndian();
            if (version > 1) throw new NotSupportedException($"Unsupported VDMX version {version}");

            var groupCount = reader.ReadUInt16BigEndian();
            var ratioCount = reader.ReadUInt16BigEndian();
            reader.EnsureAvailable(6L * ratioCount);
            if (groupCount == 0) throw new InvalidDataException("Missing VDMX groups");

            var ratios = new RatioRange[ratioCount];
            for (int i = 0; i < ratios.Length; i++)
                ratios[i] = new(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());

            // Offsets are relative to VDMX, and multiple ratios may share one group.
            var groups = new Dictionary<ushort, VdmxGroup>();
            var records = new VdmxRatio[ratioCount];
            long offsets = reader.Position;
            for (int i = 0; i < ratioCount; i++)
            {
                reader.Seek(offsets + 2 * i);
                var offset = reader.ReadUInt16BigEndian();
                if (offset < 6 + 6 * ratioCount)
                    throw new InvalidDataException("Invalid VDMX group offset");

                if (!groups.TryGetValue(offset, out var group))
                {
                    reader.Seek((long)entry.Offset + offset);
                    group = VdmxGroup.FromReader(reader);
                    groups.Add(offset, group);
                }

                records[i] = new(ratios[i], group);
            }

            return new() { Version = version, NumRecs = groupCount, Ratios = records };
        }

        public ushort Version { get; init; }
        public ushort NumRecs { get; init; }
        public IReadOnlyList<VdmxRatio> Ratios { get; init; } = [];

        /// <summary>Returns the first matching aspect ratio group, including any default group.</summary>
        public VdmxGroup? GetGroup(int xResolution, int yResolution)
        {
            if (xResolution <= 0) throw new ArgumentOutOfRangeException(nameof(xResolution));
            if (yResolution <= 0) throw new ArgumentOutOfRangeException(nameof(yResolution));
            foreach (var record in Ratios)
            {
                var range = record.Range;
                long y = (long)yResolution * range.XRatio;
                if (y >= (long)xResolution * range.YStartRatio && y <= (long)xResolution * range.YEndRatio)
                    return record.Group;
            }

            return null;
        }
    }

    public readonly record struct RatioRange(byte CharSet, byte XRatio, byte YStartRatio, byte YEndRatio);
    public sealed record VdmxRatio(RatioRange Range, VdmxGroup Group);
    public readonly record struct VdmxRecord(ushort YPelHeight, short YMax, short YMin);

    public sealed class VdmxGroup
    {
        internal static VdmxGroup FromReader(FontReader reader)
        {
            var count = reader.ReadUInt16BigEndian();
            var start = reader.ReadByte();
            var end = reader.ReadByte();
            reader.EnsureAvailable(count * 6);
            var entries = new VdmxRecord[count];
            for (int i = 0; i < count; i++)
            {
                entries[i] = new(reader.ReadUInt16BigEndian(), reader.ReadInt16BigEndian(), reader.ReadInt16BigEndian());
                if (i > 0 && entries[i].YPelHeight <= entries[i - 1].YPelHeight)
                    throw new InvalidDataException("Unsorted VDMX heights");
            }

            return new() { StartSize = start, EndSize = end, Entries = entries };
        }

        public byte StartSize { get; init; }
        public byte EndSize { get; init; }
        public IReadOnlyList<VdmxRecord> Entries { get; init; } = [];

        public VdmxRecord? GetMetrics(ushort yPelHeight)
        {
            int low = 0, high = Entries.Count - 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                var entry = Entries[mid];
                if (entry.YPelHeight < yPelHeight) low = mid + 1;
                else if (entry.YPelHeight > yPelHeight) high = mid - 1;
                else return entry;
            }

            return null;
        }
    }
}

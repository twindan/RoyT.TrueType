using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Cblc;
using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Ebsc
{
    public sealed class EbscTable
    {
        public static EbscTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var major = reader.ReadUInt16BigEndian();
            var minor = reader.ReadUInt16BigEndian();
            if (major != 2) throw new NotSupportedException($"Unsupported EBSC version {major}.{minor}");

            uint count = reader.ReadUInt32BigEndian();
            reader.EnsureAvailable(28L * count);
            var strikes = new BitmapScale[count];
            for (int i = 0; i < strikes.Length; i++)
            {
                strikes[i] = new(SbitLineMetrics.FromReader(reader), SbitLineMetrics.FromReader(reader),
                    reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            }

            return new() { MajorVersion = major, MinorVersion = minor, Strikes = strikes };
        }

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<BitmapScale> Strikes { get; init; } = [];

        public BitmapScale? GetScale(byte ppemX, byte ppemY)
        {
            foreach (var strike in Strikes)
                if (strike.PpemX == ppemX && strike.PpemY == ppemY) return strike;
            return null;
        }
    }

    public sealed record BitmapScale(SbitLineMetrics Horizontal, SbitLineMetrics Vertical,
        byte PpemX, byte PpemY, byte SubstitutePpemX, byte SubstitutePpemY);
}

using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables
{
    public sealed class LtshTable
    {
        public static LtshTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt16BigEndian();
            if (version != 0)
                throw new NotSupportedException($"Unsupported LTSH version {version}");

            var count = reader.ReadUInt16BigEndian();
            return new() { Version = version, YPixels = reader.ReadBytes(count) };
        }

        public ushort Version { get; init; }
        public ushort NumGlyphs => (ushort)YPixels.Count;

        /// <summary>Minimum vertical ppem for linear advance scaling, indexed by glyph ID.</summary>
        public IReadOnlyList<byte> YPixels { get; init; } = [];
    }
}

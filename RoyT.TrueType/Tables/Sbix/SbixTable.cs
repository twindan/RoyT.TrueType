using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace RoyT.TrueType.Tables.Sbix
{
    public sealed class SbixTable
    {
        public static SbixTable FromReader(FontReader reader, TableRecordEntry entry, ushort numGlyphs)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt16BigEndian();
            if (version != 1) throw new NotSupportedException($"Unsupported sbix version {version}");
            var flags = (SbixFlags)reader.ReadUInt16BigEndian();
            var count = reader.ReadUInt32BigEndian();
            long header = 8 + 4L * count;
            int strikeHeader = 4 + 4 * (numGlyphs + 1);
            if (header + count * (long)strikeHeader > entry.Length)
                throw new InvalidDataException("Truncated sbix strikes");

            var offsets = new uint[count + 1];
            for (int i = 0; i < count; i++) offsets[i] = reader.ReadUInt32BigEndian();
            offsets[count] = entry.Length;
            var strikes = new SbixStrike[count];
            for (int i = 0; i < count; i++)
            {
                long size = (long)offsets[i + 1] - offsets[i];
                if (offsets[i] < header || size < strikeHeader || offsets[i + 1] > entry.Length)
                    throw new InvalidDataException("Invalid sbix strike offset");
                reader.Seek((long)entry.Offset + offsets[i]);
                strikes[i] = SbixStrike.FromReader(reader, size, numGlyphs, strikeHeader);
            }

            return new() { Version = version, Flags = flags, Strikes = strikes };
        }

        public ushort Version { get; init; }
        public SbixFlags Flags { get; init; }
        public IReadOnlyList<SbixStrike> Strikes { get; init; } = [];

        public bool TryGetBitmap(uint glyphId, [NotNullWhen(true)] out SbixBitmap? bitmap)
        {
            foreach (var strike in Strikes)
                if (strike.TryGetBitmap(glyphId, out bitmap)) return true;
            bitmap = null;
            return false;
        }

        public bool TryGetBitmap(uint glyphId, int strikeIndex, [NotNullWhen(true)] out SbixBitmap? bitmap)
        {
            bitmap = null;
            return strikeIndex >= 0 && strikeIndex < Strikes.Count && Strikes[strikeIndex].TryGetBitmap(glyphId, out bitmap);
        }
    }

    [Flags]
    public enum SbixFlags : ushort
    {
        None = 0,
        Required = 1 << 0,
        DrawOutlines = 1 << 1,
    }

    public sealed class SbixStrike
    {
        internal static SbixStrike FromReader(FontReader reader, long size, ushort numGlyphs, int header)
        {
            var ppem = reader.ReadUInt16BigEndian();
            var ppi = reader.ReadUInt16BigEndian();
            var offsets = new uint[numGlyphs + 1];
            for (int i = 0; i <= numGlyphs; i++)
            {
                var offset = reader.ReadUInt32BigEndian();
                if (offset < header || offset > size || offset > int.MaxValue ||
                    (i > 0 && offset != offsets[i - 1] && offset < offsets[i - 1] + 8))
                    throw new InvalidDataException("Invalid sbix glyph offset");
                offsets[i] = offset;
            }

            return new()
            {
                Ppem = ppem,
                Ppi = ppi,
                GlyphDataOffsets = offsets,
                HeaderSize = header,
                Data = reader.ReadBytes((int)offsets[numGlyphs] - header),
            };
        }

        public ushort Ppem { get; init; }
        public ushort Ppi { get; init; }
        public IReadOnlyList<uint> GlyphDataOffsets { get; init; } = [];
        private int HeaderSize { get; init; }
        private byte[] Data { get; init; } = [];

        /// <summary>Follows dupe references within this strike, retaining the requested glyph's origin.</summary>
        public bool TryGetBitmap(uint glyphId, [NotNullWhen(true)] out SbixBitmap? bitmap)
        {
            bitmap = null;
            int count = GlyphDataOffsets.Count - 1;
            if (glyphId >= count) return false;
            int index = (int)glyphId;
            short x = 0, y = 0;
            ushort? duplicate = null;
            using var reader = new FontReader(new MemoryStream(Data, false));
            for (int depth = 0; depth < count; depth++)
            {
                int start = (int)GlyphDataOffsets[index] - HeaderSize;
                int length = (int)GlyphDataOffsets[index + 1] - HeaderSize - start;
                if (length == 0) return false;
                reader.Seek(start);
                var originX = reader.ReadInt16BigEndian();
                var originY = reader.ReadInt16BigEndian();
                if (depth == 0) (x, y) = (originX, originY);
                var type = reader.ReadAscii(4);
                if (type != "dupe")
                {
                    bitmap = new(this, x, y, type, reader.ReadBytes(length - 8), duplicate);
                    return true;
                }

                if (length < 10) throw new InvalidDataException("Missing sbix duplicate glyph ID");
                var target = reader.ReadUInt16BigEndian();
                if (target >= count) throw new InvalidDataException("Invalid sbix duplicate glyph ID");
                duplicate ??= target;
                index = target;
            }

            throw new InvalidDataException("Cyclic sbix duplicate glyph references");
        }
    }

    public sealed record SbixBitmap(SbixStrike Strike, short OriginOffsetX, short OriginOffsetY,
        string GraphicType, byte[] ImageData, ushort? DuplicateGlyphId);
}

using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Name;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cpal
{
    /// <summary>
    /// Color Palette Table
    /// </summary>
    public sealed class CpalTable
    {
        public static CpalTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt16BigEndian();
            if (version > 1)
            {
                throw new NotSupportedException($"Unsupported CPAL version {version}");
            }

            var entryCount = reader.ReadUInt16BigEndian();
            var paletteCount = reader.ReadUInt16BigEndian();
            var recordCount = reader.ReadUInt16BigEndian();
            var recordsOffset = reader.ReadUInt32BigEndian();
            if (entryCount == 0 || paletteCount == 0 || entryCount > recordCount)
            {
                throw new InvalidDataException("Invalid CPAL palette or color count");
            }

            reader.EnsureAvailable(2 * paletteCount + (version == 1 ? 12 : 0));
            var indices = new ushort[paletteCount];
            for (int i = 0; i < paletteCount; i++)
            {
                indices[i] = reader.ReadUInt16BigEndian();
                if (indices[i] + entryCount > recordCount)
                {
                    throw new InvalidDataException("CPAL palette exceeds the color record array");
                }
            }

            uint typesOffset = 0, labelsOffset = 0, entryLabelsOffset = 0;
            if (version == 1)
            {
                typesOffset = reader.ReadUInt32BigEndian();
                labelsOffset = reader.ReadUInt32BigEndian();
                entryLabelsOffset = reader.ReadUInt32BigEndian();
            }

            long headerSize = reader.Position - entry.Offset;
            void SeekArray(uint offset, int size)
            {
                if (offset < headerSize || (long)offset + size > entry.Length)
                {
                    throw new InvalidDataException("Invalid CPAL array offset or length");
                }

                reader.Seek((long)entry.Offset + offset);
            }

            NameId?[] ReadLabels(uint offset, int count)
            {
                var labels = new NameId?[count];
                if (offset != 0)
                {
                    SeekArray(offset, count * 2);
                    for (int i = 0; i < count; i++)
                    {
                        var id = reader.ReadUInt16BigEndian();
                        labels[i] = id == ushort.MaxValue ? null : (NameId)id;
                    }
                }

                return labels;
            }

            SeekArray(recordsOffset, recordCount * 4);
            var records = new ColorRecord[recordCount];
            for (int i = 0; i < records.Length; i++)
            {
                records[i] = ColorRecord.FromReader(reader);
            }

            var labels = ReadLabels(labelsOffset, paletteCount);
            var entryLabels = ReadLabels(entryLabelsOffset, entryCount);
            if (typesOffset != 0)
            {
                SeekArray(typesOffset, paletteCount * 4);
            }

            // Palettes can share any part of the same color record array.
            var palettes = new Palette[paletteCount];
            for (int i = 0; i < palettes.Length; i++)
            {
                var type = typesOffset == 0 ? PaletteTypeFlags.None : (PaletteTypeFlags)reader.ReadUInt32BigEndian();
                palettes[i] = new Palette(records, indices[i], entryCount, type, labels[i]);
            }

            return new CpalTable(version, entryCount, records, palettes, entryLabels);
        }

        private CpalTable(ushort version, ushort numPaletteEntries, ColorRecord[] records,
            Palette[] palettes, NameId?[] entryLabels)
        {
            Version = version;
            NumPaletteEntries = numPaletteEntries;
            ColorRecords = records;
            Palettes = palettes;
            PaletteEntryLabels = entryLabels;
        }

        public ushort Version { get; }
        public ushort NumPaletteEntries { get; }
        public IReadOnlyList<ColorRecord> ColorRecords { get; }
        public IReadOnlyList<Palette> Palettes { get; }
        public Palette DefaultPalette => Palettes[0];

        /// <summary>
        /// Optional name IDs indexed by color entry, shared by all palettes.
        /// </summary>
        public IReadOnlyList<NameId?> PaletteEntryLabels { get; }
    }
}

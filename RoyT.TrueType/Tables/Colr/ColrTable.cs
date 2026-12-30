using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Colr
{
    /// <summary>
    /// Color glyph definitions. Version 1 paints take precedence over version 0 layers.
    /// </summary>
    public sealed class ColrTable
    {
        public const ushort ForegroundPaletteIndex = ushort.MaxValue;

        public static ColrTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            if (entry.Length > int.MaxValue)
            {
                throw new InvalidDataException("COLR table too large");
            }

            return new ColrReader(reader.ReadBytes((int)entry.Length)).ReadTable();
        }

        public ushort Version { get; init; }
        public IReadOnlyList<BaseGlyphRecord> BaseGlyphRecords { get; init; } = [];
        public IReadOnlyList<LayerRecord> LayerRecords { get; init; } = [];
        public IReadOnlyList<BaseGlyphPaintRecord> BaseGlyphPaintRecords { get; init; } = [];
        public IReadOnlyList<Paint> LayerList { get; init; } = [];
        public IReadOnlyList<ClipRecord> Clips { get; init; } = [];
        public DeltaSetIndexMap? VarIndexMap { get; init; }
        public ItemVariationStore? ItemVariationStore { get; init; }

        /// <summary>
        /// Returns the version 0 layers in bottom-to-top order, including any fallback layers in a version 1 table.
        /// </summary>
        public IReadOnlyList<LayerRecord> GetLayers(ushort glyphId)
        {
            int low = 0, high = BaseGlyphRecords.Count - 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                var record = BaseGlyphRecords[mid];
                if (glyphId < record.GlyphId)
                    high = mid - 1;
                else if (glyphId > record.GlyphId)
                    low = mid + 1;
                else
                {
                    var layers = new LayerRecord[record.NumLayers];
                    for (int i = 0; i < layers.Length; i++)
                    {
                        layers[i] = LayerRecords[record.FirstLayerIndex + i];
                    }

                    return layers;
                }
            }

            return [];
        }

        /// <summary>
        /// Returns the version 1 root paint, or null if this glyph has no version 1 definition.
        /// </summary>
        public Paint? GetPaint(ushort glyphId)
        {
            int low = 0, high = BaseGlyphPaintRecords.Count - 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                var record = BaseGlyphPaintRecords[mid];
                if (glyphId < record.GlyphId)
                    high = mid - 1;
                else if (glyphId > record.GlyphId)
                    low = mid + 1;
                else
                    return record.Paint;
            }

            return null;
        }

        /// <summary>
        /// Resolves a variable field's zero-based position within its record to a delta set.
        /// </summary>
        public DeltaSetIndex GetDeltaSetIndex(uint varIndexBase, uint fieldIndex)
        {
            if (ItemVariationStore == null || varIndexBase == uint.MaxValue || fieldIndex > uint.MaxValue - varIndexBase)
            {
                return DeltaSetIndex.None;
            }

            uint index = varIndexBase + fieldIndex;
            return VarIndexMap?.GetIndex(index) ?? new DeltaSetIndex((ushort)(index >> 16), (ushort)(index & 0xffff));
        }
    }

    public readonly record struct BaseGlyphRecord(ushort GlyphId, ushort FirstLayerIndex, ushort NumLayers);
    public readonly record struct LayerRecord(ushort GlyphId, ushort PaletteIndex)
    {
        public bool UsesForeground => PaletteIndex == ColrTable.ForegroundPaletteIndex;
    }

    public readonly record struct BaseGlyphPaintRecord(ushort GlyphId, Paint Paint);
    public readonly record struct ClipRecord(ushort StartGlyphId, ushort EndGlyphId, ClipBox ClipBox);
    public readonly record struct ClipBox(byte Format, short XMin, short YMin, short XMax, short YMax, uint? VarIndexBase);
}

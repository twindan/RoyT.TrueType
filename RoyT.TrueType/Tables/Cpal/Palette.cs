using RoyT.TrueType.Tables.Colr;
using RoyT.TrueType.Tables.Name;
using System;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Cpal
{
    public sealed class Palette
    {
        internal Palette(ColorRecord[] records, ushort first, ushort count, PaletteTypeFlags type, NameId? label)
        {
            FirstColorRecordIndex = first;
            Colors = new ArraySegment<ColorRecord>(records, first, count);
            Type = type;
            LabelNameId = label;
        }

        public ushort FirstColorRecordIndex { get; }
        public IReadOnlyList<ColorRecord> Colors { get; }
        public PaletteTypeFlags Type { get; }
        public NameId? LabelNameId { get; }

        /// <summary>
        /// Resolves a COLR palette entry and applies the paint or color stop alpha.
        /// Returns null for an invalid index or an unspecified foreground color.
        /// </summary>
        public ColorRecord? GetColor(ushort paletteIndex, float alpha = 1f, ColorRecord? foreground = null)
        {
            ColorRecord? color = paletteIndex == ColrTable.ForegroundPaletteIndex
                ? foreground
                : paletteIndex < Colors.Count ? Colors[paletteIndex] : null;
            if (color is not { } value)
            {
                return null;
            }

            var opacity = Math.Max(0f, Math.Min(alpha, 1f));
            return value with { Alpha = (byte)Math.Round(value.Alpha * opacity, MidpointRounding.AwayFromZero) };
        }
    }
}

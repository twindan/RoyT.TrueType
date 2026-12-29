using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables.Cbdt
{
    public sealed class BitmapGlyphMetrics
    {
        internal static BitmapGlyphMetrics FromReader(FontReader reader, bool big) => new()
        {
            Height = reader.ReadByte(),
            Width = reader.ReadByte(),
            BearingX = reader.ReadSByte(),
            BearingY = reader.ReadSByte(),
            Advance = reader.ReadByte(),
            VertBearingX = big ? reader.ReadSByte() : null,
            VertBearingY = big ? reader.ReadSByte() : null,
            VertAdvance = big ? reader.ReadByte() : null,
        };

        public byte Height { get; init; }
        public byte Width { get; init; }

        /// <summary>
        /// Bearings and advance follow the strike direction for small metrics
        /// and describe horizontal layout for big metrics.
        /// </summary>
        public sbyte BearingX { get; init; }
        public sbyte BearingY { get; init; }
        public byte Advance { get; init; }
        public sbyte? VertBearingX { get; init; }
        public sbyte? VertBearingY { get; init; }
        public byte? VertAdvance { get; init; }
    }
}

using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables.Cblc
{
    public sealed class SbitLineMetrics
    {
        public static SbitLineMetrics FromReader(FontReader reader)
        {
            var metrics = new SbitLineMetrics
            {
                Ascender = reader.ReadSByte(),
                Descender = reader.ReadSByte(),
                WidthMax = reader.ReadByte(),
                CaretSlopeNumerator = reader.ReadSByte(),
                CaretSlopeDenominator = reader.ReadSByte(),
                CaretOffset = reader.ReadSByte(),
                MinOriginSB = reader.ReadSByte(),
                MinAdvanceSB = reader.ReadSByte(),
                MaxBeforeBL = reader.ReadSByte(),
                MinAfterBL = reader.ReadSByte(),
            };
            reader.ReadUInt16BigEndian(); // Padding
            return metrics;
        }

        public sbyte Ascender { get; init; }
        public sbyte Descender { get; init; }
        public byte WidthMax { get; init; }
        public sbyte CaretSlopeNumerator { get; init; }
        public sbyte CaretSlopeDenominator { get; init; }
        public sbyte CaretOffset { get; init; }
        public sbyte MinOriginSB { get; init; }
        public sbyte MinAdvanceSB { get; init; }
        public sbyte MaxBeforeBL { get; init; }
        public sbyte MinAfterBL { get; init; }
    }
}

using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables.Fvar
{
    public sealed class VariationAxisRecord
    {
        public static VariationAxisRecord FromReader(FontReader reader) => new()
        {
            AxisTag = reader.ReadAscii(4),
            MinValue = reader.ReadFixedBigEndian(),
            DefaultValue = reader.ReadFixedBigEndian(),
            MaxValue = reader.ReadFixedBigEndian(),
            Flags = (VariationAxisFlags)reader.ReadUInt16BigEndian(),
            AxisNameId = reader.ReadUInt16BigEndian(),
        };

        public string AxisTag { get; init; } = string.Empty;
        public float MinValue { get; init; }
        public float DefaultValue { get; init; }
        public float MaxValue { get; init; }
        public VariationAxisFlags Flags { get; init; }
        public ushort AxisNameId { get; init; }
        public bool IsHidden => (Flags & VariationAxisFlags.Hidden) != 0;
    }

}

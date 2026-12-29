using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables.Stat
{
    public sealed class AxisRecord
    {
        public static AxisRecord FromReader(FontReader reader) => new()
        {
            AxisTag = reader.ReadAscii(4),
            AxisNameId = reader.ReadUInt16BigEndian(),
            AxisOrdering = reader.ReadUInt16BigEndian(),
        };

        public string AxisTag { get; init; } = string.Empty;
        public ushort AxisNameId { get; init; }
        public ushort AxisOrdering { get; init; }
    }
}

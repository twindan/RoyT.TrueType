using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Variations;

namespace RoyT.TrueType.Tables.Mvar
{
    public sealed class ValueRecord
    {
        public static ValueRecord FromReader(FontReader reader) => new()
        {
            ValueTag = reader.ReadAscii(4),
            DeltaSetIndex = new DeltaSetIndex(reader.ReadUInt16BigEndian(), reader.ReadUInt16BigEndian()),
        };

        public string ValueTag { get; init; } = string.Empty;
        public DeltaSetIndex DeltaSetIndex { get; init; }
    }
}

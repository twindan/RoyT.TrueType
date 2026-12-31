using RoyT.TrueType.IO;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables
{
    public sealed class CvtTable
    {
        public static CvtTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            if (entry.Length % 2 != 0)
                throw new InvalidDataException("Incomplete control value in cvt table");

            var values = new short[entry.Length / 2];
            for (int i = 0; i < values.Length; i++)
                values[i] = reader.ReadInt16BigEndian();

            return new() { Values = values };
        }

        /// <summary>Signed control values in font units, indexed by CVT number.</summary>
        public IReadOnlyList<short> Values { get; init; } = [];
    }
}

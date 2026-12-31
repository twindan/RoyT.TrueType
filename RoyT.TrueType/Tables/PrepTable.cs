using RoyT.TrueType.IO;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables
{
    public sealed class PrepTable
    {
        public static PrepTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            if (entry.Length > int.MaxValue)
                throw new InvalidDataException("Control value program too large");

            return new() { Instructions = reader.ReadBytes((int)entry.Length) };
        }

        /// <summary>Raw TrueType control value instructions in program order.</summary>
        public IReadOnlyList<byte> Instructions { get; init; } = [];
    }
}

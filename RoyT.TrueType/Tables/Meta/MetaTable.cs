using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RoyT.TrueType.Tables.Meta
{
    public sealed class MetaTable
    {
        public static MetaTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt32BigEndian();
            if (version != 1)
                throw new NotSupportedException($"Unsupported meta version {version}");

            var flags = (MetaFlags)reader.ReadUInt32BigEndian();
            reader.ReadUInt32BigEndian(); // Reserved, formerly a redundant data offset.
            var count = reader.ReadUInt32BigEndian();
            long headerSize = 16 + 12L * count;
            if (headerSize > entry.Length || entry.Length > int.MaxValue)
                throw new InvalidDataException("Invalid meta table length");

            // Maps can share data, including private binary values.
            reader.Seek(entry.Offset + headerSize);
            var data = reader.ReadBytes((int)(entry.Length - headerSize));
            reader.Seek((long)entry.Offset + 16);
            var maps = new DataMap[count];
            string[]? design = null, supported = null;
            for (int i = 0; i < maps.Length; i++)
            {
                var tag = reader.ReadAscii(4);
                var offset = reader.ReadUInt32BigEndian();
                var length = reader.ReadUInt32BigEndian();
                if (offset < headerSize || (long)offset + length > entry.Length)
                    throw new InvalidDataException("Invalid meta data range");

                int index = (int)(offset - headerSize);
                maps[i] = new()
                {
                    Tag = tag,
                    DataOffset = offset,
                    DataLength = length,
                    Data = new ArraySegment<byte>(data, index, (int)length),
                };
                if (tag == "dlng")
                    design ??= ReadLanguages(data, index, (int)length);
                else if (tag == "slng")
                    supported ??= ReadLanguages(data, index, (int)length);
            }

            return new()
            {
                Version = version,
                Flags = flags,
                DataMaps = maps,
                DesignLanguages = design ?? [],
                SupportedLanguages = supported ?? [],
            };
        }

        private static string[] ReadLanguages(byte[] data, int index, int length)
            => Encoding.UTF8.GetString(data, index, length).Split(',')
                .Select(tag => tag.Trim()).Where(tag => tag.Length != 0).ToArray();

        public uint Version { get; init; }
        public MetaFlags Flags { get; init; }
        public IReadOnlyList<DataMap> DataMaps { get; init; } = [];
        public IReadOnlyList<string> DesignLanguages { get; init; } = [];
        public IReadOnlyList<string> SupportedLanguages { get; init; } = [];
    }

    [Flags]
    public enum MetaFlags : uint
    {
        None = 0,
    }

    public sealed class DataMap
    {
        public string Tag { get; init; } = string.Empty;
        public uint DataOffset { get; init; }
        public uint DataLength { get; init; }
        public IReadOnlyList<byte> Data { get; init; } = [];
    }
}

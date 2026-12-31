using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Dsig
{
    public sealed class DsigTable
    {
        public static DsigTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            using var bounds = reader.EnterTable(entry);
            var version = reader.ReadUInt32BigEndian();
            if (version != 1)
                throw new NotSupportedException($"Unsupported DSIG version {version}");

            var count = reader.ReadUInt16BigEndian();
            var flags = (DsigFlags)reader.ReadUInt16BigEndian();
            int headerSize = 8 + 12 * count;
            if (headerSize > entry.Length || entry.Length > int.MaxValue)
                throw new InvalidDataException("Invalid DSIG table length");

            // Keep a single copy of the block data, even if several records share a block.
            reader.Seek((long)entry.Offset + headerSize);
            var data = reader.ReadBytes((int)entry.Length - headerSize);
            using var blocks = new FontReader(new MemoryStream(data, false));
            reader.Seek((long)entry.Offset + 8);
            var records = new SignatureRecord[count];
            for (int i = 0; i < count; i++)
            {
                var format = reader.ReadUInt32BigEndian();
                var length = reader.ReadUInt32BigEndian();
                var offset = reader.ReadUInt32BigEndian();
                if (offset < headerSize || (long)offset + length > entry.Length)
                    throw new InvalidDataException("Invalid DSIG signature block range");

                int index = (int)offset - headerSize;
                IReadOnlyList<byte>? signature = null;
                if (format == 1)
                {
                    if (length < 8)
                        throw new InvalidDataException("Truncated DSIG format 1 header");

                    blocks.Seek(index + 4); // Two reserved uint16 fields
                    var packetLength = blocks.ReadUInt32BigEndian();
                    if (packetLength > length - 8)
                        throw new InvalidDataException("DSIG packet exceeds its signature block");

                    signature = new ArraySegment<byte>(data, index + 8, (int)packetLength);
                }

                records[i] = new()
                {
                    Format = format,
                    Length = length,
                    SignatureBlockOffset = offset,
                    Block = new ArraySegment<byte>(data, index, (int)length),
                    Signature = signature,
                };
            }

            return new() { Version = version, Flags = flags, SignatureRecords = records };
        }

        public uint Version { get; init; }
        public DsigFlags Flags { get; init; }
        public IReadOnlyList<SignatureRecord> SignatureRecords { get; init; } = [];
    }
}

using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables
{
    public sealed class TableRecordEntry
    {       
        public static TableRecordEntry FromReader(FontReader reader)
        {
            var tag = reader.ReadAscii(4);
            var checksum = reader.ReadUInt32BigEndian();
            var offset = reader.ReadUInt32BigEndian();
            var length = reader.ReadUInt32BigEndian();

            return new TableRecordEntry(tag, checksum, offset, length);
        }


        internal TableRecordEntry(string tag, uint checksum, uint offset, uint length)
        {
            this.Tag = tag;
            this.Checksum = checksum;
            this.Offset = offset;
            this.Length = length;
        }

        internal void ValidateRange(long streamLength)
        {
            var available = streamLength - Offset;
            if (available < Length)
            {
                throw new System.IO.InvalidDataException($"Invalid {Tag} table at offset {Offset}. Declared length is {Length} bytes, with {System.Math.Max(0, available)} bytes available.");
            }
        }

        public string Tag { get; }
        public uint Checksum { get; }
        public uint Offset { get; }
        public uint Length { get; }


        public override string ToString() => this.Tag;
    }
}

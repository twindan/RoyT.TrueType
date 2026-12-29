using System;
using System.Collections;
using RoyT.TrueType.Tables;
using System.IO;
using System.Text;

namespace RoyT.TrueType.IO
{
    /// <summary>
    /// Extended BinaryReader with helper methods for reading number and text formats
    /// common in TrueType files
    /// </summary>
    public sealed class FontReader : BinaryReader
    {
        public FontReader(Stream stream)
            : base(stream) { }

        public long Position => this.BaseStream.Position;

        private TableRecordEntry? table;

        internal TableScope EnterTable(TableRecordEntry entry)
        {
            entry.ValidateRange(BaseStream.Length);
            Seek(entry.Offset);
            return new TableScope(this, entry);
        }

        internal readonly struct TableScope : IDisposable
        {
            private readonly FontReader reader;
            private readonly TableRecordEntry? previous;

            internal TableScope(FontReader reader, TableRecordEntry entry)
            {
                this.reader = reader;
                previous = reader.table;
                reader.table = entry;
            }

            public void Dispose() => reader.table = previous;
        }

        internal void EnsureAvailable(long count)
        {
            if (table != null)
            {
                var position = Position;
                if (position < table.Offset || count > (long)table.Offset + table.Length - position)
                {
                    throw new InvalidDataException($"Cannot read {count} bytes at offset {position} in {table.Tag} table (offset {table.Offset}, length {table.Length}).");
                }
            }
            else if (BaseStream.CanSeek && count > BaseStream.Length - Position)
            {
                throw new InvalidDataException($"Truncated font data at offset {Position}. Expected {count} bytes.");
            }
        }

        public override byte[] ReadBytes(int count)
        {
            EnsureAvailable(count);
            var bytes = base.ReadBytes(count);
            if (bytes.Length != count)
            {
                throw new InvalidDataException($"Truncated font data. Expected {count} bytes, got {bytes.Length}.");
            }
            return bytes;
        }

        public override byte ReadByte()
        {
            EnsureAvailable(1);
            return base.ReadByte();
        }

        public override sbyte ReadSByte() => unchecked((sbyte)ReadByte());

        public short ReadInt16BigEndian()
        {
            var bytes = ReadBigEndian(2);
            return BitConverter.ToInt16(bytes, 0);
        }               

        public ushort ReadUInt16BigEndian()
        {
            var bytes = ReadBigEndian(2);
            return BitConverter.ToUInt16(bytes, 0);
        }       

        public uint ReadUInt32BigEndian()
        {
            var bytes = ReadBigEndian(4);
            return BitConverter.ToUInt32(bytes, 0);
        }

        public long ReadInt64BigEndian()
        {
            var bytes = ReadBigEndian(8);
            return BitConverter.ToInt64(bytes, 0);
        }

        public string ReadAscii(int length)
        {            
            var bytes = this.ReadBytes(length);
            return Encoding.ASCII.GetString(bytes);
        }

        public string ReadBigEndianUnicode(int length)
        {
            var bytes = ReadBytes(length);
            return Encoding.BigEndianUnicode.GetString(bytes).Replace("\0", string.Empty);
        }
     
        public BitArray ReadBitsBigEndian(int numberOfBytes)
        {
            var bytes = ReadBigEndian(numberOfBytes);
            return new BitArray(bytes);
        }

        /// <summary>
        /// Reads a 32 bit signed fixed point number (16.16)        
        /// </summary>
        public float ReadFixedBigEndian()
        {
            var dec = this.ReadInt16BigEndian();
            var frac = this.ReadUInt16BigEndian();
            return dec + frac / 65536f;
        }

        public float ReadF2Dot14BigEndian() => this.ReadInt16BigEndian() / 16384f;

        private byte[] ReadBigEndian(int count)
        {
            var data = ReadBytes(count);

            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(data);
            }

            return data;
        }

        public void Seek(long offset, SeekOrigin seekOrigin = SeekOrigin.Begin)
        {            
            if (table != null)
            {
                var target = seekOrigin switch
                {
                    SeekOrigin.Current => Position + offset,
                    SeekOrigin.End => BaseStream.Length + offset,
                    _ => offset
                };
                if (target < table.Offset || target > (long)table.Offset + table.Length)
                {
                    throw new InvalidDataException($"Offset {target} is outside the {table.Tag} table (offset {table.Offset}, length {table.Length}).");
                }
            }
            this.BaseStream.Seek(offset, seekOrigin);
        }        
    }
}

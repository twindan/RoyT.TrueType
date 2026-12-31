using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace RoyT.TrueType.Tables.Cff
{
    internal sealed partial class CffReader(byte[] data, bool cff2 = false)
    {
        internal CffTable Read(ushort? glyphCount)
        {
            using var reader = new FontReader(new MemoryStream(data, false));
            var major = reader.ReadByte();
            var minor = reader.ReadByte();
            if (major != 1 || minor != 0)
                throw new NotSupportedException($"Unsupported CFF version {major}.{minor}");
            var size = reader.ReadByte();
            var offSize = reader.ReadByte();
            if (size < 4 || offSize is < 1 or > 4)
                throw new InvalidDataException("Invalid CFF header");
            reader.Seek(size);

            var names = ReadIndex(reader);
            var dictionaries = ReadIndex(reader);
            if (names.Length != 1 || dictionaries.Length != 1)
                throw new InvalidDataException("OpenType CFF requires exactly one font");

            var strings = Array.ConvertAll(ReadIndex(reader), ReadString);
            var globals = ReadIndex(reader);
            var top = ReadFontDictionary(dictionaries[0]);
            var ops = top.Operators;
            if (Integer(ops, CffOperator.CharStringType, 2) != 2)
                throw new NotSupportedException("Expected CFF Type 2 charstrings");

            reader.Seek(Integer(ops, CffOperator.CharStrings));
            var programs = ReadIndex(reader);
            int count = programs.Length;
            if (count == 0 || (glyphCount.HasValue && glyphCount != count))
                throw new InvalidDataException("Invalid CFF glyph count");

            bool cid = ops.ContainsKey(CffOperator.ROS);
            var charset = ReadCharset(reader, Integer(ops, CffOperator.Charset, 0), count, cid);
            CffFontDictionary[] fonts = [];
            byte[] select = [];
            ushort[] encoding = [];
            if (cid)
            {
                reader.Seek(Integer(ops, CffOperator.FDArray));
                var array = ReadIndex(reader);
                if (array.Length is 0 or > 256) throw new InvalidDataException("Invalid CFF FDArray");
                fonts = Array.ConvertAll(array, ReadFontDictionary);
                reader.Seek(Integer(ops, CffOperator.FDSelect));
                select = Array.ConvertAll(ReadFDSelect(reader, count, fonts.Length), id => (byte)id);
            }
            else
            {
                foreach (var sid in charset)
                    if (sid >= CffStandardData.Strings.Length + strings.Length)
                        throw new InvalidDataException("Invalid CFF charset SID");
                encoding = ReadEncoding(reader, Integer(ops, CffOperator.Encoding, 0), charset);
            }

            return new()
            {
                MajorVersion = major, MinorVersion = minor, HeaderSize = size, OffSize = offSize,
                FontName = ReadString(names[0]), TopDictionary = top, Strings = strings,
                GlobalSubroutines = globals, CharStrings = programs, Charset = charset,
                Encoding = encoding, FontDictionaries = fonts, FDSelect = select,
            };
        }

        private string ReadString(ArraySegment<byte> bytes)
            => Encoding.ASCII.GetString(data, bytes.Offset, bytes.Count);

        private ArraySegment<byte>[] ReadIndex(FontReader reader, int limit = int.MaxValue)
        {
            uint rawCount = cff2 ? reader.ReadUInt32BigEndian() : reader.ReadUInt16BigEndian();
            if (rawCount > limit) throw new InvalidDataException("Invalid CFF INDEX count");
            int count = (int)rawCount;
            if (count == 0) return [];

            int size = reader.ReadByte();
            if (size is < 1 or > 4) throw new InvalidDataException("Invalid CFF INDEX offSize");
            reader.EnsureAvailable((count + 1L) * size);
            int start = (int)reader.Position + (count + 1) * size;
            var objects = new ArraySegment<byte>[count];
            int previous = start;
            for (int i = 0; i <= count; i++)
            {
                long offset = 0;
                for (int j = 0; j < size; j++)
                    offset = (offset << 8) | reader.ReadByte();

                // INDEX offsets are one-based, relative to the first object byte.
                long end = start + offset - 1;
                if ((i == 0 && offset != 1) || end < previous || end > data.Length)
                    throw new InvalidDataException("Invalid CFF INDEX offset");
                if (i != 0) objects[i - 1] = new(data, previous, (int)end - previous);
                previous = (int)end;
            }
            reader.Seek(previous);
            return objects;
        }

        private CffFontDictionary ReadFontDictionary(ArraySegment<byte> bytes)
        {
            var ops = ReadDict(bytes.Offset, bytes.Count);
            if (!ops.TryGetValue(CffOperator.Private, out var operands))
            {
                if (cff2) throw new InvalidDataException("Missing CFF2 Private DICT");
                return new() { Operators = ops };
            }

            if (operands.Count != 2) throw new InvalidDataException("Invalid CFF Private operands");
            int size = NonNegativeInteger(operands[0]);
            int offset = NonNegativeInteger(operands[1]);
            List<CffBlend>? blends = cff2 ? new() : null;
            var local = ReadDict(offset, size, blends);
            ArraySegment<byte>[] subrs = [];
            if (local.ContainsKey(CffOperator.Subrs))
            {
                using var reader = new FontReader(new MemoryStream(data, false));
                int relative = Integer(local, CffOperator.Subrs);
                if (relative > data.Length - offset)
                    throw new InvalidDataException("Invalid CFF local subroutine offset");
                reader.Seek(offset + relative);
                subrs = ReadIndex(reader);
            }
            return new() { Operators = ops, PrivateDictionary = local, LocalSubroutines = subrs, Blends = blends ?? [] };
        }

        private static int Integer(IReadOnlyDictionary<CffOperator, IReadOnlyList<double>> ops,
            CffOperator op, int? fallback = null)
        {
            if (!ops.TryGetValue(op, out var values))
                return fallback ?? throw new InvalidDataException($"Missing CFF {op}");
            if (values.Count != 1) throw new InvalidDataException($"Invalid CFF {op} operands");
            return NonNegativeInteger(values[0]);
        }

        private static int NonNegativeInteger(double value)
        {
            if (value < 0 || value > int.MaxValue || value != Math.Truncate(value))
                throw new InvalidDataException("Invalid CFF integer");
            return (int)value;
        }

        private Dictionary<CffOperator, IReadOnlyList<double>> ReadDict(int offset, int size, List<CffBlend>? blends = null)
        {
            if (offset > data.Length - size) throw new InvalidDataException("Invalid CFF DICT range");
            using var reader = new FontReader(new MemoryStream(data, offset, size, false));
            var result = new Dictionary<CffOperator, IReadOnlyList<double>>();
            var operands = new List<double>();
            int vsIndex = 0;
            int firstBlend = 0;
            while (reader.Position < size)
            {
                int b = reader.ReadByte();
                if (b <= 21 || (cff2 && b <= 27))
                {
                    if (b == 12) b = 0x0C00 | reader.ReadByte();
                    if (blends != null)
                    {
                        if (b == (int)CffOperator.VsIndex)
                        {
                            if (operands.Count != 1 || blends.Count != 0 || result.ContainsKey(CffOperator.VsIndex))
                                throw new InvalidDataException("Invalid CFF2 vsindex");
                            vsIndex = NonNegativeInteger(operands[0]);
                            GetRegionCount(vsIndex);
                        }
                        if (b == (int)CffOperator.Blend)
                        {
                            ReadBlend(operands, vsIndex, blends);
                            continue;
                        }
                        for (; firstBlend < blends.Count; firstBlend++)
                            blends[firstBlend] = blends[firstBlend] with { Operator = (CffOperator)b };
                    }
                    result[(CffOperator)b] = operands.ToArray();
                    operands.Clear();
                    continue;
                }

                if (operands.Count >= (cff2 ? 513 : 48)) throw new InvalidDataException("Too many CFF DICT operands");
                operands.Add(b switch
                {
                    28 => reader.ReadInt16BigEndian(),
                    29 => unchecked((int)reader.ReadUInt32BigEndian()),
                    30 => ReadReal(reader),
                    >= 32 and <= 246 => b - 139,
                    >= 247 and <= 250 => (b - 247) * 256 + reader.ReadByte() + 108,
                    >= 251 and <= 254 => -(b - 251) * 256 - reader.ReadByte() - 108,
                    _ => throw new InvalidDataException("Invalid CFF DICT byte"),
                });
            }
            if (operands.Count != 0) throw new InvalidDataException("Missing CFF DICT operator");
            return result;
        }

        private static double ReadReal(FontReader reader)
        {
            var text = new StringBuilder();
            while (true)
            {
                int pair = reader.ReadByte();
                for (int shift = 4; shift >= 0; shift -= 4)
                {
                    int digit = (pair >> shift) & 15;
                    if (digit == 15)
                    {
                        if (double.TryParse(text.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture,
                            out var value) && !double.IsInfinity(value)) return value;
                        throw new InvalidDataException("Invalid CFF real number");
                    }
                    switch (digit)
                    {
                        case 10: text.Append('.'); break;
                        case 11: text.Append('E'); break;
                        case 12: text.Append("E-"); break;
                        case 13: throw new InvalidDataException("Reserved CFF real digit");
                        case 14: text.Append('-'); break;
                        default: text.Append((char)('0' + digit)); break;
                    }
                }
            }
        }
    }
}

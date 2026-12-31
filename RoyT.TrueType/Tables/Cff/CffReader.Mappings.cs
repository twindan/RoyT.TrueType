using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Cff
{
    internal sealed partial class CffReader
    {
        private static ushort[] ReadCharset(FontReader reader, int offset, int count, bool cid)
        {
            var charset = new ushort[count]; // Glyph zero is always .notdef.
            if (offset <= 2)
            {
                if (cid) throw new InvalidDataException("Predefined charset in CID font");
                if (offset == 0)
                {
                    if (count > 229) throw new InvalidDataException("Invalid ISOAdobe charset size");
                    for (int i = 1; i < count; i++) charset[i] = (ushort)i;
                }
                else
                {
                    var predefined = offset == 1 ? CffStandardData.ExpertCharset : CffStandardData.ExpertSubsetCharset;
                    if (count > predefined.Length) throw new InvalidDataException("Invalid Expert charset size");
                    Array.Copy(predefined, charset, count);
                }
                return charset;
            }

            reader.Seek(offset);
            var format = reader.ReadByte();
            if (format > 2) throw new InvalidDataException("Invalid CFF charset format");
            for (int i = 1; i < count;)
            {
                int first = reader.ReadUInt16BigEndian();
                int left = format switch { 0 => 0, 1 => reader.ReadByte(), _ => reader.ReadUInt16BigEndian() };
                if (left >= count - i || first + left > ushort.MaxValue)
                    throw new InvalidDataException("Invalid CFF charset range");
                for (int j = 0; j <= left; j++) charset[i++] = (ushort)(first + j);
            }
            return charset;
        }

        private static ushort[] ReadEncoding(FontReader reader, int offset, ushort[] charset)
        {
            var glyphs = new Dictionary<ushort, ushort>();
            for (int i = 1; i < charset.Length; i++) glyphs[charset[i]] = (ushort)i;

            var encoding = new ushort[256];
            if (offset <= 1)
            {
                var predefined = offset == 0 ? CffStandardData.StandardEncoding : CffStandardData.ExpertEncoding;
                for (int i = 0; i < encoding.Length; i++)
                    glyphs.TryGetValue(predefined[i], out encoding[i]);
                return encoding;
            }

            reader.Seek(offset);
            int format = reader.ReadByte();
            bool supplements = (format & 0x80) != 0;
            format &= 0x7F;
            if (format > 1) throw new InvalidDataException("Invalid CFF encoding format");
            int count = reader.ReadByte();
            int glyph = 1;
            for (int i = 0; i < count; i++)
            {
                int first = reader.ReadByte();
                int left = format == 0 ? 0 : reader.ReadByte();
                if (first + left >= encoding.Length || glyph + left >= charset.Length)
                    throw new InvalidDataException("Invalid CFF encoding range");
                for (int j = 0; j <= left; j++) encoding[first + j] = (ushort)glyph++;
            }

            if (supplements)
            {
                int extra = reader.ReadByte();
                for (int i = 0; i < extra; i++)
                {
                    int code = reader.ReadByte();
                    if (!glyphs.TryGetValue(reader.ReadUInt16BigEndian(), out encoding[code]))
                        throw new InvalidDataException("Invalid CFF encoding supplement");
                }
            }
            return encoding;
        }

        private ushort[] ReadFDSelect(FontReader reader, int count, int fontCount)
        {
            var select = new ushort[count];
            var format = reader.ReadByte();
            switch (format)
            {
                case 0:
                    for (int i = 0; i < count; i++) select[i] = reader.ReadByte();
                    break;
                case 3:
                case 4 when cff2:
                    uint ReadId() => format == 4 ? reader.ReadUInt32BigEndian() : reader.ReadUInt16BigEndian();
                    uint ranges = ReadId();
                    uint first = ReadId();
                    if (first != 0 || ranges > count) throw new InvalidDataException("Invalid CFF FDSelect header");
                    for (int i = 0; i < ranges; i++)
                    {
                        ushort index = format == 4 ? reader.ReadUInt16BigEndian() : reader.ReadByte();
                        uint next = ReadId();
                        if (next <= first || next > count)
                            throw new InvalidDataException("Invalid CFF FDSelect range");
                        while (first < next) select[first++] = index;
                    }
                    if (first != count) throw new InvalidDataException("Invalid CFF FDSelect sentinel");
                    break;
                default:
                    throw new InvalidDataException("Invalid CFF FDSelect format");
            }
            foreach (var index in select)
                if (index >= fontCount) throw new InvalidDataException("Invalid CFF font dictionary index");
            return select;
        }
    }
}

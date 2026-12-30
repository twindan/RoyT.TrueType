using System;
using System.Text;
using System.Globalization;
using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables.Name
{
    public class NameRecord
    {
        public static NameRecord FromReader(FontReader reader, long storageStart)
        {  
            var platformId = (Platform)reader.ReadUInt16BigEndian();
            var encodingId = reader.ReadUInt16BigEndian();
            var languageId = reader.ReadUInt16BigEndian();
            var language = LanguageIdConverter.ToCulture(platformId, languageId);
            var nameId     = (NameId)reader.ReadUInt16BigEndian();
            var length     = reader.ReadUInt16BigEndian();
            var offset     = reader.ReadUInt16BigEndian();

            var end = reader.Position;
            reader.Seek(storageStart + offset);
            var text = ReadString(reader, platformId, encodingId, length);
            reader.Seek(end);

            return new NameRecord(platformId, encodingId, language, nameId, length, offset, text);
        }

        private static string ReadString(FontReader reader, Platform platform, ushort encodingId, ushort length)
        {
            // OpenType lists the deprecated ISO encoding IDs in the cmap specification.
            if (platform == Platform.ISO)
            {
                switch (encodingId)
                {
                    case 0: return reader.ReadAscii(length);
                    case 1: return reader.ReadBigEndianUnicode(length); // ISO 10646
                    case 2: return Encoding.GetEncoding("iso-8859-1").GetString(reader.ReadBytes(length));
                }
            }

            // Windows name strings use UTF-16BE even for ShiftJIS and Johab IDs.
            if (platform == Platform.Unicode && encodingId <= 4 ||
                platform == Platform.Windows && encodingId is 0 or 1 or 2 or 6 or 10)
            {
                return reader.ReadBigEndianUnicode(length);
            }

            if (platform == Platform.Macintosh && encodingId is 9 or 10 or 11)
            {
                return MacIndicEncoding.Decode(encodingId, reader.ReadBytes(length));
            }
            
            // custom platforms are not supported, but processed
            if (platform == Platform.Custom)
                return "";
            
            var codePage = (platform, encodingId) switch
            {
                (Platform.Windows, 3) => 936,  // PRC
                (Platform.Windows, 4) => 950,  // Big5
                (Platform.Windows, 5) => 949,  // Wansung
                (Platform.Macintosh, 0) => 10000,  // Roman
                (Platform.Macintosh, 1) => 10001,  // Japanese
                (Platform.Macintosh, 2) => 10002,  // Traditional Chinese
                (Platform.Macintosh, 3) => 10003,  // Korean
                (Platform.Macintosh, 4) => 10004,  // Arabic
                (Platform.Macintosh, 5) => 10005,  // Hebrew
                (Platform.Macintosh, 6) => 10006,  // Greek
                (Platform.Macintosh, 7) => 10007,  // Cyrillic
                (Platform.Macintosh, 21) => 10021, // Thai
                (Platform.Macintosh, 25) => 10008, // Simplified Chinese
                (Platform.Macintosh, 29) => 10029, // Slavic (Central European)
                _ => throw new NotSupportedException(
                    $"Unsupported name record platform ID {(ushort)platform}, encoding ID {encodingId}.")
            };

            var encoding = CodePagesEncodingProvider.Instance.GetEncoding(codePage)
                ?? throw new NotSupportedException($"Name record code page {codePage} is unavailable.");
            return encoding.GetString(reader.ReadBytes(length));
        }

        public NameRecord(
            Platform platformId,
            ushort encodingId,
            CultureInfo language,
            NameId nameId,
            ushort length,
            ushort offset,
            string text)
        {
            this.PlatformId = platformId;
            this.EncodingId = encodingId;
            this.Language = language;
            this.NameId = nameId;
            this.Length = length;
            this.Offset = offset;
            this.Text = text;
        }

        public Platform PlatformId { get; }
        public ushort EncodingId { get; }
        public CultureInfo Language { get; }
        public NameId NameId { get; }
        public ushort Length { get; }
        public ushort Offset { get; }
        public string Text { get; }

        public override string ToString() => $"{this.NameId}:  {this.Text}";
    }
}

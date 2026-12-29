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
            if (platform == Platform.Unicode || platform == Platform.Windows && encodingId is 0 or 1 or 10)
            {
                return reader.ReadBigEndianUnicode(length);
            }

            // Macintosh script IDs are not code page numbers. Keep unsupported records
            // available for metadata inspection without guessing their text encoding.
            var codePage = platform == Platform.Macintosh ? encodingId switch
            {
                0 => 10000,  // Roman
                1 => 10001,  // Japanese
                2 => 10002,  // Traditional Chinese
                3 => 10003,  // Korean
                25 => 10008, // Simplified Chinese
                _ => 0
            } : 0;

            return codePage == 0 ? string.Empty
                : CodePagesEncodingProvider.Instance.GetEncoding(codePage)?.GetString(reader.ReadBytes(length)) ?? string.Empty;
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
using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace RoyT.TrueType.Tables.Svg
{
    public sealed class SvgDocumentRecord
    {
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly Lazy<string> document;

        internal SvgDocumentRecord(Lazy<string> document)
        {
            this.document = document;
        }

        internal static string Decode(byte[] payload, int index, int length, bool compressed)
        {
            if (!compressed)
            {
                return Utf8.GetString(payload, index, length);
            }

            using var stream = new MemoryStream(payload, index, length, false);
            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Utf8, false);
            return reader.ReadToEnd();
        }

        public ushort StartGlyphId { get; init; }
        public ushort EndGlyphId { get; init; }
        public uint SvgDocOffset { get; init; }
        public uint SvgDocLength { get; init; }
        public bool IsCompressed { get; init; }

        /// <summary>
        /// The complete SVG markup, decoded on first access.
        /// </summary>
        public string Document => this.document.Value;
    }
}

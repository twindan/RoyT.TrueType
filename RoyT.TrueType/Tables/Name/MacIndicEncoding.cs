using System;
using System.Text;

namespace RoyT.TrueType.Tables.Name
{
    // Mac OS script mappings from https://www.unicode.org/Public/MAPPINGS/VENDORS/APPLE/
    // DEVANAGA.TXT, GURMUKHI.TXT and GUJARATI.TXT. The low half is ASCII.
    internal static class MacIndicEncoding
    {
        private const string Devanagari =
            "\u00d7\u2212\u2013\u2014\u2018\u2019\u2026\u2022\u00a9\u00ae\u2122\ufffd\ufffd\ufffd\ufffd\ufffd" + // 80
            "\u0965\u0970\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd" + // 90
            "\ufffd\u0901\u0902\u0903\u0905\u0906\u0907\u0908\u0909\u090a\u090b\u090e\u090f\u0910\u090d\u0912" + // a0
            "\u0913\u0914\u0911\u0915\u0916\u0917\u0918\u0919\u091a\u091b\u091c\u091d\u091e\u091f\u0920\u0921" + // b0
            "\u0922\u0923\u0924\u0925\u0926\u0927\u0928\u0929\u092a\u092b\u092c\u092d\u092e\u092f\u095f\u0930" + // c0
            "\u0931\u0932\u0933\u0934\u0935\u0936\u0937\u0938\u0939\u200e\u093e\u093f\u0940\u0941\u0942\u0943" + // d0
            "\u0946\u0947\u0948\u0945\u094a\u094b\u094c\u0949\u094d\u093c\u0964\ufffd\ufffd\ufffd\ufffd\ufffd" + // e0
            "\ufffd\u0966\u0967\u0968\u0969\u096a\u096b\u096c\u096d\u096e\u096f\ufffd\ufffd\ufffd\ufffd\ufffd"; // f0

        private const string Gurmukhi =
            "\u00d7\u2212\u2013\u2014\u2018\u2019\u2026\u2022\u00a9\u00ae\u2122\ufffd\ufffd\ufffd\ufffd\ufffd" + // 80
            "\u0a71\u0a5c\u0a73\u0a72\u0a74\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd" + // 90
            "\ufffd\ufffd\u0a02\ufffd\u0a05\u0a06\u0a07\u0a08\u0a09\u0a0a\ufffd\ufffd\u0a0f\u0a10\ufffd\ufffd" + // a0
            "\u0a13\u0a14\ufffd\u0a15\u0a16\u0a17\u0a18\u0a19\u0a1a\u0a1b\u0a1c\u0a1d\u0a1e\u0a1f\u0a20\u0a21" + // b0
            "\u0a22\u0a23\u0a24\u0a25\u0a26\u0a27\u0a28\ufffd\u0a2a\u0a2b\u0a2c\u0a2d\u0a2e\u0a2f\ufffd\u0a30" + // c0
            "\ufffd\u0a32\ufffd\ufffd\u0a35\u0a36\ufffd\u0a38\u0a39\u200e\u0a3e\u0a3f\u0a40\u0a41\u0a42\ufffd" + // d0
            "\ufffd\u0a47\u0a48\ufffd\ufffd\u0a4b\u0a4c\ufffd\u0a4d\u0a3c\u0964\ufffd\ufffd\ufffd\ufffd\ufffd" + // e0
            "\ufffd\u0a66\u0a67\u0a68\u0a69\u0a6a\u0a6b\u0a6c\u0a6d\u0a6e\u0a6f\ufffd\ufffd\ufffd\ufffd\ufffd"; // f0

        private const string Gujarati =
            "\u00d7\u2212\u2013\u2014\u2018\u2019\u2026\u2022\u00a9\u00ae\u2122\ufffd\ufffd\ufffd\ufffd\ufffd" + // 80
            "\u0965\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd\ufffd" + // 90
            "\ufffd\u0a81\u0a82\u0a83\u0a85\u0a86\u0a87\u0a88\u0a89\u0a8a\u0a8b\ufffd\u0a8f\u0a90\u0a8d\ufffd" + // a0
            "\u0a93\u0a94\u0a91\u0a95\u0a96\u0a97\u0a98\u0a99\u0a9a\u0a9b\u0a9c\u0a9d\u0a9e\u0a9f\u0aa0\u0aa1" + // b0
            "\u0aa2\u0aa3\u0aa4\u0aa5\u0aa6\u0aa7\u0aa8\ufffd\u0aaa\u0aab\u0aac\u0aad\u0aae\u0aaf\ufffd\u0ab0" + // c0
            "\ufffd\u0ab2\u0ab3\ufffd\u0ab5\u0ab6\u0ab7\u0ab8\u0ab9\u200e\u0abe\u0abf\u0ac0\u0ac1\u0ac2\u0ac3" + // d0
            "\ufffd\u0ac7\u0ac8\u0ac5\ufffd\u0acb\u0acc\u0ac9\u0acd\u0abc\u0964\ufffd\ufffd\ufffd\ufffd\ufffd" + // e0
            "\ufffd\u0ae6\u0ae7\u0ae8\u0ae9\u0aea\u0aeb\u0aec\u0aed\u0aee\u0aef\ufffd\ufffd\ufffd\ufffd\ufffd"; // f0

        public static string Decode(ushort script, byte[] bytes)
        {
            var table = script switch
            {
                9 => Devanagari,
                10 => Gurmukhi,
                11 => Gujarati,
                _ => throw new NotSupportedException($"Unsupported Macintosh Indic script {script}.")
            };

            var text = new StringBuilder(bytes.Length);
            for (int i = 0; i < bytes.Length; i++)
            {
                var current = bytes[i];
                if (i + 1 < bytes.Length)
                {
                    var next = bytes[i + 1];
                    if (current == 0xe8 && next is 0xe8 or 0xe9)
                    {
                        // Explicit or soft halant: virama followed by ZWNJ or ZWJ.
                        text.Append(table[0xe8 - 0x80]).Append(next == 0xe8 ? '\u200c' : '\u200d');
                        i++;
                        continue;
                    }

                    if (next == 0xe9 && DecodeNuktaPair(script, current) is char combined)
                    {
                        text.Append(combined);
                        i++;
                        continue;
                    }

                    // The extension prefix reserves a pair, with no characters assigned.
                    if (current == 0xf0 && next is >= 0xa1 and <= 0xee)
                        i++;
                }

                text.Append(current < 0x80 ? (char)current : table[current - 0x80]);
            }
            return text.ToString();
        }

        private static char? DecodeNuktaPair(ushort script, byte first) => (script, first) switch
        {
            (9, 0xa1) => '\u0950',
            (9, 0xa6) => '\u090c',
            (9, 0xa7) => '\u0961',
            (9, 0xaa) => '\u0960',
            (9, 0xdb) => '\u0962',
            (9, 0xdc) => '\u0963',
            (9, 0xdf) => '\u0944',
            (9, 0xea) => '\u093d',
            (11, 0xa1) => '\u0ad0',
            (11, 0xaa) => '\u0ae0',
            (11, 0xdf) => '\u0ac4',
            _ => null
        };
    }
}

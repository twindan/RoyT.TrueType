using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Dsig
{
    public sealed class SignatureRecord
    {
        public uint Format { get; init; }
        public uint Length { get; init; }
        public uint SignatureBlockOffset { get; init; }

        /// <summary>Entire encoded block, including its format-specific header.</summary>
        public IReadOnlyList<byte> Block { get; init; } = [];

        /// <summary>Unverified PKCS#7 packet for format 1. Null for unknown block formats.</summary>
        public IReadOnlyList<byte>? Signature { get; init; }
    }
}

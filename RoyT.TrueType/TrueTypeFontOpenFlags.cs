using System;

namespace RoyT.TrueType
{
    [Flags]
    public enum TrueTypeFontOpenFlags
    {
        None = 0,
        
        /// <summary>
        /// Opens the reader in strict mode, rejecting certain malformed files.
        /// </summary>
        Strict = 1<<0
    }
}
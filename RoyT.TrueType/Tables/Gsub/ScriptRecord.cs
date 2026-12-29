using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Gsub
{
    public sealed class ScriptRecord
    {
        public string ScriptTag { get; init; } = string.Empty;
        public LanguageSystem? DefaultLanguageSystem { get; init; }
        public IReadOnlyList<LanguageSystem> LanguageSystems { get; init; } = [];
    }

    public sealed class LanguageSystem
    {
        /// <summary>
        /// Null for the default language system.
        /// </summary>
        public string? LanguageTag { get; init; }
        public ushort? RequiredFeatureIndex { get; init; }
        public IReadOnlyList<ushort> FeatureIndices { get; init; } = [];
    }
}

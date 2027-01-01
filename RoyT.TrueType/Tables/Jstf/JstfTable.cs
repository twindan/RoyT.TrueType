using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Gpos;
using RoyT.TrueType.Tables.Layout;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Jstf
{
    public sealed class JstfTable
    {
        public static JstfTable FromReader(FontReader reader, TableRecordEntry entry)
            => FromReader(reader, entry, TrueTypeFontOpenFlags.None);

        internal static JstfTable FromReader(FontReader reader, TableRecordEntry entry, TrueTypeFontOpenFlags flags)
            => LayoutReader.FromReader(reader, entry, flags).ReadJstf();

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<JstfScript> Scripts { get; init; } = [];
    }

    public sealed record JstfScript(string ScriptTag, IReadOnlyList<ushort> ExtenderGlyphs,
        JstfLanguageSystem? DefaultLanguageSystem, IReadOnlyList<JstfLanguageSystem> LanguageSystems);

    public sealed record JstfLanguageSystem(string? LanguageTag, IReadOnlyList<JstfPriority> Priorities);

    public sealed record JstfPriority(JstfAdjustment Shrinkage, JstfAdjustment Extension);

    /// <summary>
    /// Enable and disable lists index the font's GSUB and GPOS lookups.
    /// Maximum adjustments are separate positioning lookups embedded in JSTF.
    /// </summary>
    public sealed record JstfAdjustment(IReadOnlyList<ushort> GsubEnable, IReadOnlyList<ushort> GsubDisable,
        IReadOnlyList<ushort> GposEnable, IReadOnlyList<ushort> GposDisable,
        IReadOnlyList<PositioningLookup> Maximums);
}

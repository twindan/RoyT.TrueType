using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Layout;
using RoyT.TrueType.Tables.Variations;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Base
{
    public sealed class BaseTable
    {
        public static BaseTable FromReader(FontReader reader, TableRecordEntry entry)
            => LayoutReader.FromReader(reader, entry).ReadBase();

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public BaselineAxis? HorizontalAxis { get; init; }
        public BaselineAxis? VerticalAxis { get; init; }
        public ItemVariationStore? ItemVariationStore { get; init; }
    }

    public sealed record BaselineAxis(IReadOnlyList<string> BaselineTags, IReadOnlyList<BaseScript> Scripts);
    public sealed record BaseScript(string ScriptTag, BaseValues? BaseValues, MinMax? DefaultMinMax,
        IReadOnlyList<LanguageExtents> Languages);
    public sealed record LanguageExtents(string LanguageTag, MinMax Extents);
    public sealed record BaseValues(ushort DefaultBaselineIndex, IReadOnlyList<BaseCoord> Coordinates);
    public sealed record MinMax(BaseCoord? Min, BaseCoord? Max, IReadOnlyList<FeatureExtents> Features);
    public sealed record FeatureExtents(string FeatureTag, BaseCoord? Min, BaseCoord? Max);
    public sealed record BaseCoord(ushort Format, short Coordinate, ushort? ReferenceGlyph = null,
        ushort? ReferencePoint = null, DeviceTable? Device = null);
}

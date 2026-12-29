using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Avar;
using RoyT.TrueType.Tables.Cbdt;
using RoyT.TrueType.Tables.Cblc;
using RoyT.TrueType.Tables.Cmap;
using RoyT.TrueType.Tables.Cvar;
using RoyT.TrueType.Tables.Fvar;
using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Gvar;
using RoyT.TrueType.Tables.Hmtx;
using RoyT.TrueType.Tables.Kern;
using RoyT.TrueType.Tables.Mvar;
using RoyT.TrueType.Tables.Name;
using RoyT.TrueType.Tables.Stat;
using RoyT.TrueType.Tables.Svg;
using RoyT.TrueType.Tables.Vmtx;
using RoyT.TrueType.Tables.Vvar;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType
{
    public sealed class TrueTypeFont
    {
        public static TrueTypeFont FromFile(string path)
        {
            using var fstream = File.OpenRead(path);
            using var reader = new FontReader(fstream);

            return FromStream(reader, path);
        }

        public static IReadOnlyList<TrueTypeFont> FromCollectionFile(string path)
        {
            using var fstream = File.OpenRead(path);
            using var reader = new FontReader(fstream);

            var header = TtcHeader.Parse(reader);

            List<TrueTypeFont> fonts = new();
            foreach (var offset in header.TableDirectoryOffsets)
            {
                reader.Seek(offset);
                fonts.Add(FromStream(reader, path));
            }

            return fonts;
        }

        public static TrueTypeFont FromStream(FontReader reader, string source)
        {
            var offsetTable = OffsetTable.FromReader(reader);
            var entries = ReadTableRecords(reader, offsetTable);

            var cmap = ReadCmapTable(source, reader, entries);
            var cblc = ReadCblcTable(reader, entries);
            var cbdt = ReadCbdtTable(reader, entries, cblc);
            var name = ReadNameTable(source, reader, entries);
            var head = ReadHeadTable(source, reader, entries);
            var maxp = ReadMaxpTable(source, reader, entries);
            var os2 = ReadOs2Table(reader, entries);
            var kern = ReadKernTable(reader, entries);
            var fvar = ReadFvarTable(reader, entries);
            var avar = ReadAvarTable(reader, entries);
            var cvar = ReadCvarTable(reader, entries, fvar.Axes.Count);
            var gvar = ReadGvarTable(reader, entries);
            var stat = ReadStatTable(reader, entries);
            var svg = ReadSvgTable(reader, entries);
            var gsub = ReadGsubTable(reader, entries);
            var post = ReadPostTable(reader, entries);
            var mvar = ReadMvarTable(reader, entries);
            var vvar = ReadVvarTable(reader, entries);
            var hhea = ReadHheaTable(reader, entries);
            var vhea = ReadVheaTable(reader, entries);
            var hmtx = ReadHmtxTable(reader, entries, hhea.NumberOfHMetrics, maxp.NumGlyphs);
            var vmtx = ReadVmtxTable(reader, entries, vhea.NumberOfVMetrics, maxp.NumGlyphs);

            return new TrueTypeFont(source, offsetTable, entries, cmap, name, kern)
            {
                Os2Table = os2,
                CblcTable = cblc,
                CbdtTable = cbdt,
                FvarTable = fvar,
                AvarTable = avar,
                CvarTable = cvar,
                GvarTable = gvar,
                StatTable = stat,
                SvgTable = svg,
                GsubTable = gsub,
                PostTable = post,
                MvarTable = mvar,
                VvarTable = vvar,
                HeadTable = head,
                MaxpTable = maxp,
                HheaTable = hhea,
                HmtxTable = hmtx,
                VheaTable = vhea,
                VmtxTable = vmtx,
            };
        }

        public static bool TryGetTablePosition(FontReader reader, string tableName, out long offset)
        {
            reader.Seek(0);
            var offsetTable = OffsetTable.FromReader(reader);
            var entries = ReadTableRecords(reader, offsetTable);

            if (entries.TryGetValue(tableName, out var cmapEntry))
            {
                offset = cmapEntry.Offset;
                return true;
            }

            offset = 0;
            return false;
        }

        private static IReadOnlyDictionary<string, TableRecordEntry> ReadTableRecords(FontReader reader, OffsetTable offsetTable)
        {
            reader.EnsureAvailable(16L * offsetTable.Tables);
            var entries = new Dictionary<string, TableRecordEntry>(offsetTable.Tables);
            for (var i = 0; i < offsetTable.Tables; i++)
            {
                var entry = TableRecordEntry.FromReader(reader);
                entry.ValidateRange(reader.BaseStream.Length);
                entries.Add(entry.Tag, entry);
            }

            return entries;
        }

        private static CmapTable ReadCmapTable(string path, FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.cmap, out var cmapEntry))
            {
                using var bounds = reader.EnterTable(cmapEntry);
                return CmapTable.FromReader(reader);
            }

            throw new Exception(
                $"Font {path} does not contain a Character To Glyph Index Mapping Table (cmap)");

        }

        private static NameTable ReadNameTable(string path, FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {            
            if (entries.TryGetValue(TrueTypeTableNames.name, out var nameEntry))
            {
                using var bounds = reader.EnterTable(nameEntry);
                return NameTable.FromReader(reader);
            }

            throw new Exception(
                $"Font {path} does not contain a Name Table (name)");
        }

        private static HeadTable ReadHeadTable(string path, FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.head, out var entry))
            {
                return HeadTable.FromReader(reader, entry);
            }

            throw new Exception(
                $"Font {path} does not contain a Font Header Table (head)");
        }

        private static MaxpTable ReadMaxpTable(string path, FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.maxp, out var entry))
            {
                return MaxpTable.FromReader(reader, entry);
            }

            throw new Exception(
                $"Font {path} does not contain a Maximum Profile Table (maxp)");
        }

        private static Os2Table ReadOs2Table(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.os2, out var entry))
            {
                return Os2Table.FromReader(reader, entry);
            }

            return default;
        }

        private static KernTable ReadKernTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.kern, out var kernEntry))
            {
                using var bounds = reader.EnterTable(kernEntry);
                return KernTable.FromReader(reader);
            }

            return KernTable.Empty;            
        }

        private static CblcTable ReadCblcTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.cblc, out var entry))
            {
                return CblcTable.FromReader(reader, entry);
            }

            return CblcTable.Empty;
        }

        private static CbdtTable ReadCbdtTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries, CblcTable cblc)
        {
            if (entries.TryGetValue(TrueTypeTableNames.cbdt, out var entry))
            {
                return CbdtTable.FromReader(reader, entry, cblc);
            }

            return CbdtTable.Empty;
        }

        private static FvarTable ReadFvarTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.fvar, out var entry))
            {
                return FvarTable.FromReader(reader, entry);
            }

            return FvarTable.Empty;
        }

        private static AvarTable ReadAvarTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.avar, out var entry))
            {
                return AvarTable.FromReader(reader, entry);
            }

            return AvarTable.Empty;
        }

        private static CvarTable ReadCvarTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries, int axisCount)
        {
            if (entries.TryGetValue(TrueTypeTableNames.cvar, out var entry))
            {
                return CvarTable.FromReader(reader, entry, axisCount);
            }

            return CvarTable.Empty;
        }

        private static GvarTable ReadGvarTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.gvar, out var entry))
            {
                return GvarTable.FromReader(reader, entry);
            }

            return GvarTable.Empty;
        }

        private static StatTable ReadStatTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.stat, out var entry))
            {
                return StatTable.FromReader(reader, entry);
            }

            return StatTable.Empty;
        }

        private static SvgTable ReadSvgTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.svg, out var entry))
            {
                return SvgTable.FromReader(reader, entry);
            }

            return SvgTable.Empty;
        }

        private static GsubTable ReadGsubTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.gsub, out var entry))
            {
                return GsubTable.FromReader(reader, entry);
            }

            return GsubTable.Empty;
        }

        private static PostTable ReadPostTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.post, out var entry))
            {
                return PostTable.FromReader(reader, entry);
            }

            return PostTable.Empty;
        }

        private static MvarTable ReadMvarTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.mvar, out var entry))
            {
                return MvarTable.FromReader(reader, entry);
            }

            return MvarTable.Empty;
        }

        private static VvarTable ReadVvarTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.vvar, out var entry))
            {
                return VvarTable.FromReader(reader, entry);
            }

            return VvarTable.Empty;
        }

        private static HheaTable ReadHheaTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.hhea, out var entry))
            {
                return HheaTable.FromReader(reader, entry);
            }

            return HheaTable.Empty;
        }
        
        private static HmtxTable ReadHmtxTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries, ushort metricsCount, ushort glyphCount)
        {
            if (entries.TryGetValue(TrueTypeTableNames.hmtx, out var entry))
            {
                return HmtxTable.FromReader(reader, entry, metricsCount, glyphCount);
            }

            return HmtxTable.Empty;
        }

        private static VheaTable ReadVheaTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            if (entries.TryGetValue(TrueTypeTableNames.vhea, out var entry))
            {
                return VheaTable.FromReader(reader, entry);
            }

            return VheaTable.Empty;
        }

        private static VmtxTable ReadVmtxTable(FontReader reader, IReadOnlyDictionary<string, TableRecordEntry> entries, ushort metricsCount, int glyphCount)
        {
            if (entries.TryGetValue(TrueTypeTableNames.vmtx, out var entry))
            {
                return VmtxTable.FromReader(reader, entry, metricsCount, glyphCount);
            }

            return VmtxTable.Empty;
        }

        private TrueTypeFont(string source, OffsetTable offsetTable, IReadOnlyDictionary<string, TableRecordEntry> entries, CmapTable cmapTable, NameTable nameTable, KernTable kernTable)
        {
            this.Source = source;
            this.OffsetTable = offsetTable;
            this.TableRecordEntries = entries;
            this.CmapTable = cmapTable;
            this.NameTable = nameTable;
            this.KernTable = kernTable;
        }

        public string Source { get; }
        public OffsetTable OffsetTable { get; }
        public IReadOnlyDictionary<string, TableRecordEntry> TableRecordEntries { get; }
        
        /// <summary>
        /// Contains information to get the glyph that corresponds to each supported character
        /// </summary>
        public CmapTable CmapTable { get; }

        /// <summary>
        /// Color bitmap sizes and glyph locations.
        /// </summary>
        public CblcTable CblcTable { get; init; }

        /// <summary>
        /// Color bitmap images and glyph metrics.
        /// </summary>
        public CbdtTable CbdtTable { get; init; }

        /// <summary>
        /// Contains the (translated) name of this font, copyright notices, etc...
        /// </summary>
        public NameTable NameTable { get; }

        /// <summary>
        /// Consists of a set of metrics and other data that are required in OpenType fonts
        /// </summary>
        public Os2Table Os2Table { get; init; }

        /// <summary>
        /// Consists of global information about the font
        /// </summary>
        public HeadTable HeadTable { get; init; }

        /// <summary>
        /// Contains the memory requirements for this font.
        /// </summary>
        public MaxpTable MaxpTable { get; init; }

        /// <summary>
        /// Contains adjustment to horizontal/vertical positions between glyphs
        /// </summary>
        public KernTable KernTable { get; }

        /// <summary>
        /// Variation axes and named instances. Both lists are empty for non-variable fonts.
        /// </summary>
        public FvarTable FvarTable { get; init; }

        /// <summary>
        /// Axis Variations Table
        /// </summary>
        public AvarTable AvarTable { get; init; }

        /// <summary>
        /// CVT Variations Table
        /// </summary>
        public CvarTable CvarTable { get; init; }

        /// <summary>
        /// Glyph Variations Table
        /// </summary>
        public GvarTable GvarTable { get; init; }

        /// <summary>
        /// Design axes and named style attributes for static and variable fonts.
        /// </summary>
        public StatTable StatTable { get; init; }

        /// <summary>
        /// SVG documents describing individual glyphs or ranges of glyphs.
        /// </summary>
        public SvgTable SvgTable { get; init; }

        /// <summary>
        /// Script, language and feature-specific glyph substitutions.
        /// </summary>
        public GsubTable GsubTable { get; init; }

        /// <summary>
        /// PostScript metrics and glyph names indexed by glyph ID.
        /// </summary>
        public PostTable PostTable { get; init; }

        /// <summary>
        /// Variation data for font-wide metrics.
        /// </summary>
        public MvarTable MvarTable { get; init; }

        /// <summary>
        /// Variation data for per-glyph vertical metrics.
        /// </summary>
        public VvarTable VvarTable { get; init; }

        /// <summary>
        /// Contains information for horizontal layout
        /// </summary>
        public HheaTable HheaTable { get; init; }

        /// <summary>
        /// Horizontal Metrics Table
        /// </summary>
        public HmtxTable HmtxTable { get; init; }
        
        /// <summary>
        /// Contains information for vertical layout
        /// </summary>
        public VheaTable VheaTable { get; init; }

        /// <summary>
        /// Vertical Metrics Table
        /// </summary>
        public VmtxTable VmtxTable { get; init; }

        /// <summary>
        /// Converts user coordinates in fvar axis order to normalized coordinates,
        /// including any avar segment mappings.
        /// </summary>
        public float[] NormalizeCoordinates(IReadOnlyList<float> coordinates)
        {
            var axes = FvarTable.Axes;
            if (coordinates.Count != axes.Count)
            {
                throw new ArgumentException("Expected one coordinate per axis", nameof(coordinates));
            }

            var normalized = new float[axes.Count];
            var maps = AvarTable.AxisSegmentMaps;
            for (int i = 0; i < axes.Count; i++)
            {
                var axis = axes[i];
                float value = Math.Max(axis.MinValue, Math.Min(axis.MaxValue, coordinates[i]));
                float difference = value - axis.DefaultValue;
                float range = difference < 0 ? axis.DefaultValue - axis.MinValue : axis.MaxValue - axis.DefaultValue;
                float coordinate = range == 0 ? 0 : (float)Math.Round(65536.0 * difference / range) / 65536f;
                if (maps.Count == axes.Count)
                {
                    coordinate = maps[i].Map(coordinate);
                }

                // Convert the mapped 16.16 value to F2DOT14, rounding ties toward positive infinity.
                int fixedValue = (int)Math.Round(coordinate * 65536.0);
                normalized[i] = ((fixedValue + 2) >> 2) / 16384f;
            }

            return normalized;
        }

        public override string ToString() => this.Source;
    }
}

using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Avar;
using RoyT.TrueType.Tables.Base;
using RoyT.TrueType.Tables.Gdef;
using RoyT.TrueType.Tables.Gpos;
using RoyT.TrueType.Tables.Cbdt;
using RoyT.TrueType.Tables.Cblc;
using RoyT.TrueType.Tables.Cmap;
using RoyT.TrueType.Tables.Colr;
using RoyT.TrueType.Tables.Cff;
using RoyT.TrueType.Tables.Cff2;
using RoyT.TrueType.Tables.Ebdt;
using RoyT.TrueType.Tables.Eblc;
using RoyT.TrueType.Tables.Ebsc;
using RoyT.TrueType.Tables.Sbix;
using RoyT.TrueType.Tables.Glyf;
using RoyT.TrueType.Tables.Cpal;
using RoyT.TrueType.Tables.Cvar;
using RoyT.TrueType.Tables.Dsig;
using RoyT.TrueType.Tables.Merg;
using RoyT.TrueType.Tables.Meta;
using RoyT.TrueType.Tables.Fvar;
using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Gvar;
using RoyT.TrueType.Tables.Hmtx;
using RoyT.TrueType.Tables.Hvar;
using RoyT.TrueType.Tables.Mathematics;
using RoyT.TrueType.Tables.Jstf;
using RoyT.TrueType.Tables.Vdmx;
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
        public static TrueTypeFont FromFile(string path, TrueTypeFontOpenFlags flags = TrueTypeFontOpenFlags.None)
        {
            using var fstream = File.OpenRead(path);
            using var reader = new FontReader(fstream);

            return FromStream(reader, path, flags);
        }

        public static IReadOnlyList<TrueTypeFont> FromCollectionFile(string path, TrueTypeFontOpenFlags flags = TrueTypeFontOpenFlags.None)
        {
            using var fstream = File.OpenRead(path);
            using var reader = new FontReader(fstream);

            var header = TtcHeader.Parse(reader);
            var collectionSignature = header.DsigTag == 0x44534947
                ? DsigTable.FromReader(reader, new TableRecordEntry(TrueTypeTableNames.DSIG, 0, header.DsigOffset, header.DsigLength))
                : null;

            List<TrueTypeFont> fonts = new();
            foreach (var offset in header.TableDirectoryOffsets)
            {
                reader.Seek(offset);
                fonts.Add(FromStream(reader, path, collectionSignature, flags));
            }

            return fonts;
        }

        public static TrueTypeFont FromStream(FontReader reader, string source, TrueTypeFontOpenFlags flags = TrueTypeFontOpenFlags.None)
            => FromStream(reader, source, null, flags);

        private static TrueTypeFont FromStream(FontReader reader, string source, DsigTable? collectionSignature, TrueTypeFontOpenFlags flags = TrueTypeFontOpenFlags.None)
        {
            var offsetTable = OffsetTable.FromReader(reader);
            var entries = ReadTableRecords(reader, offsetTable);

            T? Read<T>(string tag, Func<FontReader, TableRecordEntry, T?> parse) where T : class
                => entries.TryGetValue(tag, out var entry) ? parse(reader, entry) : null;

            T? ReadBounded<T>(string tag, Func<FontReader, T> parse) where T : class
            {
                return Read(tag, (r, entry) =>
                {
                    using var bounds = r.EnterTable(entry);
                    return parse(r);
                });
            }

            var cblc = Read(TrueTypeTableNames.CBLC, CblcTable.FromReader);
            var eblc = Read(TrueTypeTableNames.EBLC, (r, entry) => EblcTable.FromReader(r, entry, flags));
            var fvar = Read(TrueTypeTableNames.fvar, FvarTable.FromReader);
            var head = Read(TrueTypeTableNames.head, HeadTable.FromReader);
            var maxp = Read(TrueTypeTableNames.maxp, MaxpTable.FromReader);
            var loca = head == null || maxp == null ? null : Read(TrueTypeTableNames.loca,
                (r, entry) => LocaTable.FromReader(r, entry, head.IndexToLocFormat, maxp.NumGlyphs));
            var hhea = Read(TrueTypeTableNames.hhea, HheaTable.FromReader);
            var vhea = Read(TrueTypeTableNames.vhea, VheaTable.FromReader);

            return new TrueTypeFont(source, offsetTable, entries)
            {
                CmapTable = ReadBounded(TrueTypeTableNames.cmap, CmapTable.FromReader),
                ColrTable = Read(TrueTypeTableNames.COLR, ColrTable.FromReader),
                CpalTable = Read(TrueTypeTableNames.CPAL, CpalTable.FromReader),
                NameTable = ReadBounded(TrueTypeTableNames.name, NameTable.FromReader),
                KernTable = ReadBounded(TrueTypeTableNames.kern, KernTable.FromReader),
                HeadTable = head,
                LocaTable = loca,
                GlyfTable = loca == null ? null : Read(TrueTypeTableNames.glyf,
                    (r, entry) => GlyfTable.FromReader(r, entry, loca)),
                CffTable = Read(TrueTypeTableNames.CFF,
                    (r, entry) => CffTable.FromReader(r, entry, maxp?.NumGlyphs)),
                Cff2Table = Read(TrueTypeTableNames.CFF2,
                    (r, entry) => Cff2Table.FromReader(r, entry, maxp?.NumGlyphs)),
                MaxpTable = maxp,
                Os2Table = Read(TrueTypeTableNames.OS2, Os2Table.FromReader),
                CblcTable = cblc,
                EblcTable = eblc,
                EbdtTable = eblc == null ? null : Read(TrueTypeTableNames.EBDT,
                    (r, entry) => EbdtTable.FromReader(r, entry, eblc)),
                EbscTable = Read(TrueTypeTableNames.EBSC, EbscTable.FromReader),
                SbixTable = maxp == null ? null : Read(TrueTypeTableNames.sbix,
                    (r, entry) => SbixTable.FromReader(r, entry, maxp.NumGlyphs)),
                CbdtTable = cblc == null ? null : Read(TrueTypeTableNames.CBDT,
                    (r, entry) => CbdtTable.FromReader(r, entry, cblc)),
                FvarTable = fvar,
                AvarTable = Read(TrueTypeTableNames.avar, AvarTable.FromReader),
                CvarTable = fvar == null ? null : Read(TrueTypeTableNames.cvar,
                    (r, entry) => CvarTable.FromReader(r, entry, fvar.Axes.Count)),
                GvarTable = Read(TrueTypeTableNames.gvar, GvarTable.FromReader),
                StatTable = Read(TrueTypeTableNames.STAT, StatTable.FromReader),
                SvgTable = Read(TrueTypeTableNames.SVG, SvgTable.FromReader),
                BaseTable = Read(TrueTypeTableNames.BASE, BaseTable.FromReader),
                GdefTable = Read(TrueTypeTableNames.GDEF, (r, entry) => GdefTable.FromReader(r, entry, flags)),
                JstfTable = Read(TrueTypeTableNames.JSTF, (r, entry) => JstfTable.FromReader(r, entry, flags)),
                CvtTable = Read(TrueTypeTableNames.cvt, CvtTable.FromReader),
                FpgmTable = Read(TrueTypeTableNames.fpgm, FpgmTable.FromReader),
                MergTable = Read(TrueTypeTableNames.MERG, MergTable.FromReader),
                MetaTable = Read(TrueTypeTableNames.meta, MetaTable.FromReader),
                PrepTable = Read(TrueTypeTableNames.prep, PrepTable.FromReader),
                VdmxTable = Read(TrueTypeTableNames.VDMX, VdmxTable.FromReader),
                DsigTable = Read(TrueTypeTableNames.DSIG, DsigTable.FromReader),
                CollectionDsigTable = collectionSignature,
                LtshTable = Read(TrueTypeTableNames.LTSH, LtshTable.FromReader),
                GaspTable = Read(TrueTypeTableNames.gasp, GaspTable.FromReader),
                HdmxTable = maxp == null ? null : Read(TrueTypeTableNames.hdmx,
                    (r, entry) => HdmxTable.FromReader(r, entry, maxp.NumGlyphs)),
                HvarTable = Read(TrueTypeTableNames.HVAR, HvarTable.FromReader),
                MathTable = Read(TrueTypeTableNames.MATH, (r, entry) => MathTable.FromReader(r, entry, flags)),
                PcltTable = Read(TrueTypeTableNames.PCLT, PcltTable.FromReader),
                VorgTable = Read(TrueTypeTableNames.VORG, VorgTable.FromReader),
                GposTable = Read(TrueTypeTableNames.GPOS, (r, entry) => GposTable.FromReader(r, entry, flags)),
                GsubTable = Read(TrueTypeTableNames.GSUB, (r, entry) => GsubTable.FromReader(r, entry, flags)),
                PostTable = Read(TrueTypeTableNames.post, PostTable.FromReader),
                MvarTable = Read(TrueTypeTableNames.MVAR, MvarTable.FromReader),
                VvarTable = Read(TrueTypeTableNames.VVAR, VvarTable.FromReader),
                HheaTable = hhea,
                HmtxTable = hhea == null || maxp == null ? null : Read(TrueTypeTableNames.hmtx,
                    (r, entry) => HmtxTable.FromReader(r, entry, hhea.NumberOfHMetrics, maxp.NumGlyphs)),
                VheaTable = vhea,
                VmtxTable = vhea == null || maxp == null ? null : Read(TrueTypeTableNames.vmtx,
                    (r, entry) => VmtxTable.FromReader(r, entry, vhea.NumberOfVMetrics, maxp.NumGlyphs)),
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
                // ignore duplicate tables
                if ( !entries.ContainsKey(entry.Tag) )
                    entries.Add(entry.Tag, entry);
            }

            return entries;
        }

        private TrueTypeFont(string source, OffsetTable offsetTable, IReadOnlyDictionary<string, TableRecordEntry> entries)
        {
            this.Source = source;
            this.OffsetTable = offsetTable;
            this.TableRecordEntries = entries;
        }

        public string Source { get; }
        public OffsetTable OffsetTable { get; }
        public IReadOnlyDictionary<string, TableRecordEntry> TableRecordEntries { get; }
        
        /// <summary>
        /// Contains information to get the glyph that corresponds to each supported character
        /// </summary>
        public CmapTable? CmapTable { get; init; }

        /// <summary>
        /// Color glyph layers and paint graphs.
        /// </summary>
        public ColrTable? ColrTable { get; init; }

        /// <summary>
        /// Color palettes for COLR and SVG glyphs.
        /// </summary>
        public CpalTable? CpalTable { get; init; }

        /// <summary>
        /// Color bitmap sizes and glyph locations.
        /// </summary>
        public CblcTable? CblcTable { get; init; }

        /// <summary>
        /// Color bitmap images and glyph metrics.
        /// </summary>
        public CbdtTable? CbdtTable { get; init; }

        /// <summary>Embedded bitmap strikes and glyph locations.</summary>
        public EblcTable? EblcTable { get; init; }

        /// <summary>Embedded bitmap images, components and metrics.</summary>
        public EbdtTable? EbdtTable { get; init; }

        /// <summary>Substitute strikes and metrics for scaled embedded bitmaps.</summary>
        public EbscTable? EbscTable { get; init; }

        /// <summary>Standard bitmap graphics and glyph origins.</summary>
        public SbixTable? SbixTable { get; init; }

        /// <summary>
        /// Contains the (translated) name of this font, copyright notices, etc...
        /// </summary>
        public NameTable? NameTable { get; init; }

        /// <summary>
        /// Consists of a set of metrics and other data that are required in OpenType fonts
        /// </summary>
        public Os2Table? Os2Table { get; init; }

        /// <summary>
        /// Consists of global information about the font
        /// </summary>
        public HeadTable? HeadTable { get; init; }

        /// <summary>
        /// Contains the memory requirements for this font.
        /// </summary>
        public MaxpTable? MaxpTable { get; init; }

        /// <summary>
        /// Contains adjustment to horizontal/vertical positions between glyphs
        /// </summary>
        public KernTable? KernTable { get; init; }

        /// <summary>
        /// Variation axes and named instances.
        /// </summary>
        public FvarTable? FvarTable { get; init; }

        /// <summary>
        /// Axis Variations Table
        /// </summary>
        public AvarTable? AvarTable { get; init; }

        /// <summary>
        /// CVT Variations Table
        /// </summary>
        public CvarTable? CvarTable { get; init; }

        /// <summary>
        /// Glyph Variations Table
        /// </summary>
        public GvarTable? GvarTable { get; init; }

        /// <summary>
        /// Design axes and named style attributes for static and variable fonts.
        /// </summary>
        public StatTable? StatTable { get; init; }

        /// <summary>
        /// SVG documents describing individual glyphs or ranges of glyphs.
        /// </summary>
        public SvgTable? SvgTable { get; init; }

        /// <summary>
        /// Script, language and feature-specific glyph substitutions.
        /// </summary>
        public GsubTable? GsubTable { get; init; }

        /// <summary>Baseline coordinates and extents.</summary>
        public BaseTable? BaseTable { get; init; }

        /// <summary>Glyph classes, attachment points and ligature carets.</summary>
        public GdefTable? GdefTable { get; init; }

        /// <summary>Glyph positioning rules.</summary>
        public GposTable? GposTable { get; init; }

        /// <summary>Glyph offsets relative to the glyf table.</summary>
        public LocaTable? LocaTable { get; init; }

        /// <summary>TrueType glyph outlines and component references.</summary>
        public GlyfTable? GlyfTable { get; init; }

        /// <summary>Compact Font Format version 1 dictionaries and Type 2 glyph programs.</summary>
        public CffTable? CffTable { get; init; }

        /// <summary>Compact Font Format version 2 dictionaries, variation data and glyph programs.</summary>
        public Cff2Table? Cff2Table { get; init; }

        /// <summary>Script and language-specific justification rules.</summary>
        public JstfTable? JstfTable { get; init; }

        /// <summary>Control values for TrueType hinting.</summary>
        public CvtTable? CvtTable { get; init; }

        /// <summary>TrueType font program bytecode.</summary>
        public FpgmTable? FpgmTable { get; init; }

        /// <summary>Glyph merge classes and directional antialiasing rules (MERG).</summary>
        public MergTable? MergTable { get; init; }

        /// <summary>Tagged font metadata, including language declarations (meta).</summary>
        public MetaTable? MetaTable { get; init; }

        /// <summary>TrueType control value program (prep).</summary>
        public PrepTable? PrepTable { get; init; }

        /// <summary>Vertical device metrics by aspect ratio and pixel height.</summary>
        public VdmxTable? VdmxTable { get; init; }

        /// <summary>Digital signatures in this font's table directory.</summary>
        public DsigTable? DsigTable { get; init; }

        /// <summary>Digital signatures covering the entire collection, shared by its fonts.</summary>
        public DsigTable? CollectionDsigTable { get; init; }

        /// <summary>Linear advance width thresholds in pixels per em, indexed by glyph ID.</summary>
        public LtshTable? LtshTable { get; init; }

        /// <summary>Grid-fitting and smoothing behavior by pixel size.</summary>
        public GaspTable? GaspTable { get; init; }

        /// <summary>Horizontal device widths by pixel size and glyph ID.</summary>
        public HdmxTable? HdmxTable { get; init; }

        /// <summary>Variations of horizontal advances and side bearings.</summary>
        public HvarTable? HvarTable { get; init; }

        /// <summary>Mathematical typesetting constants, glyph adjustments and variants.</summary>
        public MathTable? MathTable { get; init; }

        /// <summary>PCL 5 printer font information.</summary>
        public PcltTable? PcltTable { get; init; }

        /// <summary>Default and per-glyph vertical origins.</summary>
        public VorgTable? VorgTable { get; init; }

        /// <summary>
        /// PostScript metrics and glyph names indexed by glyph ID.
        /// </summary>
        public PostTable? PostTable { get; init; }

        /// <summary>
        /// Variation data for font-wide metrics.
        /// </summary>
        public MvarTable? MvarTable { get; init; }

        /// <summary>
        /// Variation data for per-glyph vertical metrics.
        /// </summary>
        public VvarTable? VvarTable { get; init; }

        /// <summary>
        /// Contains information for horizontal layout
        /// </summary>
        public HheaTable? HheaTable { get; init; }

        /// <summary>
        /// Horizontal Metrics Table
        /// </summary>
        public HmtxTable? HmtxTable { get; init; }
        
        /// <summary>
        /// Contains information for vertical layout
        /// </summary>
        public VheaTable? VheaTable { get; init; }

        /// <summary>
        /// Vertical Metrics Table
        /// </summary>
        public VmtxTable? VmtxTable { get; init; }

        /// <summary>
        /// Converts user coordinates in fvar axis order to normalized coordinates,
        /// including any avar segment mappings.
        /// </summary>
        public float[] NormalizeCoordinates(IReadOnlyList<float> coordinates)
        {
            var axes = FvarTable?.Axes ?? Array.Empty<VariationAxisRecord>();
            if (coordinates.Count != axes.Count)
            {
                throw new ArgumentException("Expected one coordinate per axis", nameof(coordinates));
            }

            var normalized = new float[axes.Count];
            var maps = AvarTable?.AxisSegmentMaps;
            for (int i = 0; i < axes.Count; i++)
            {
                var axis = axes[i];
                float value = Math.Max(axis.MinValue, Math.Min(axis.MaxValue, coordinates[i]));
                float difference = value - axis.DefaultValue;
                float range = difference < 0 ? axis.DefaultValue - axis.MinValue : axis.MaxValue - axis.DefaultValue;
                float coordinate = range == 0 ? 0 : (float)Math.Round(65536.0 * difference / range) / 65536f;
                if (maps?.Count == axes.Count)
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

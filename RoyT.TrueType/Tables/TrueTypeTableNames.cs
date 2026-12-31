namespace RoyT.TrueType.Tables
{
    public static class TrueTypeTableNames
    {
        /// <summary>
        /// All four-character table tags supported by the font reader.
        /// </summary>
        public static readonly string[] AllSupportedTables =
        [
            avar, BASE, CBDT, CBLC, CFF, CFF2, cmap, COLR, CPAL, cvar,
            cvt, DSIG, EBDT, EBLC, EBSC, fpgm, fvar, gasp, GDEF, glyf,
            GPOS, GSUB, gvar, hdmx, head, hhea, hmtx, HVAR, JSTF, kern,
            loca, LTSH, MATH, maxp, MERG, meta, MVAR, name, OS2, PCLT,
            post, prep, sbix, STAT, SVG, VDMX, vhea, vmtx, VORG, VVAR
        ];
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/avar">Axis Variations Table</see>
        /// </summary>
        public const string avar = "avar";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/base">Baseline Table</see>
        /// </summary>
        public const string BASE = "BASE";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cbdt">Color Bitmap Data Table</see>
        /// </summary>
        public const string CBDT = "CBDT";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cblc">Color Bitmap Location Table</see>
        /// </summary>
        public const string CBLC = "CBLC";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cff">Compact Font Format (Version 1)</see>
        /// </summary>
        public const string CFF = "CFF ";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cff2">Compact Font Format Version 2 Table</see>
        /// </summary>
        public const string CFF2 = "CFF2";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cmap">Character to Glyph Index Mapping Table</see>
        /// </summary>
        public const string cmap = "cmap";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/colr">Color Table</see>
        /// </summary>
        public const string COLR = "COLR";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cpal">Color Palette Table</see>
        /// </summary>
        public const string CPAL = "CPAL";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cvar">CVT Variations Table</see>
        /// </summary>
        public const string cvar = "cvar";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/cvt">Control Value Table</see>
        /// </summary>
        public const string cvt = "cvt ";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/dsig">Digital Signature Table</see>
        /// </summary>
        public const string DSIG = "DSIG";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/ebdt">Embedded Bitmap Data Table</see>
        /// </summary>
        public const string EBDT = "EBDT";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/eblc">Embedded Bitmap Location Table</see>
        /// </summary>
        public const string EBLC = "EBLC";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/ebsc">Embedded Bitmap Scaling Table</see>
        /// </summary>
        public const string EBSC = "EBSC";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/fpgm">Font Program</see>
        /// </summary>
        public const string fpgm = "fpgm";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/fvar">Font Variations Table</see>
        /// </summary>
        public const string fvar = "fvar";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/gasp">Grid-fitting and Scan-conversion Procedure Table</see>
        /// </summary>
        public const string gasp = "gasp";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/gdef">Glyph Definition Table</see>
        /// </summary>
        public const string GDEF = "GDEF";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/glyf">Glyph Data</see>
        /// </summary>
        public const string glyf = "glyf";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/gpos">Glyph Positioning Table</see>
        /// </summary>
        public const string GPOS = "GPOS";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/gsub">Glyph Substitution Table</see>
        /// </summary>
        public const string GSUB = "GSUB";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/gvar">Glyph Variations Table</see>
        /// </summary>
        public const string gvar = "gvar";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/hdmx">Horizontal Device Metrics</see>
        /// </summary>
        public const string hdmx = "hdmx";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/head">Font Header Table</see>
        /// </summary>
        public const string head = "head";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/hhea">Horizontal Header Table</see>
        /// </summary>
        public const string hhea = "hhea";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/hmtx">Horizontal Metrics Table</see>
        /// </summary>
        public const string hmtx = "hmtx";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/hvar">Horizontal Metrics Variations Table</see>
        /// </summary>
        public const string HVAR = "HVAR";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/jstf">Justification Table</see>
        /// </summary>
        public const string JSTF = "JSTF";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/kern">Kerning</see>
        /// </summary>
        public const string kern = "kern";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/loca">Index to Location</see>
        /// </summary>
        public const string loca = "loca";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/ltsh">Linear Threshold</see>
        /// </summary>
        public const string LTSH = "LTSH";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/math">Mathematical Typesetting Table</see>
        /// </summary>
        public const string MATH = "MATH";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/maxp">Maximum Profile</see>
        /// </summary>
        public const string maxp = "maxp";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/merg">Merge Table</see>
        /// </summary>
        public const string MERG = "MERG";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/meta">Metadata Table</see>
        /// </summary>
        public const string meta = "meta";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/mvar">Metrics Variations Table</see>
        /// </summary>
        public const string MVAR = "MVAR";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/name">Naming Table</see>
        /// </summary>
        public const string name = "name";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/os2">OS/2 and Windows Metrics Table</see>
        /// </summary>
        public const string OS2 = "OS/2";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/pclt">PCL 5 Table</see>
        /// </summary>
        public const string PCLT = "PCLT";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/post">PostScript Table</see>
        /// </summary>
        public const string post = "post";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/prep">Control Value Program</see>
        /// </summary>
        public const string prep = "prep";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/sbix">Standard Bitmap Graphics Table</see>
        /// </summary>
        public const string sbix = "sbix";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/stat">Style Attributes Table</see>
        /// </summary>
        public const string STAT = "STAT";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/svg">The SVG (Scalable Vector Graphics) Table</see>
        /// </summary>
        public const string SVG = "SVG ";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/vhea">Vertical Header Table</see>
        /// </summary>
        public const string vhea = "vhea";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/vdmx">Vertical Device Metrics</see>
        /// </summary>
        public const string VDMX = "VDMX";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/vmtx">Vertical Metrics Table</see>
        /// </summary>
        public const string vmtx = "vmtx";

        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/vorg">Vertical Origin Table</see>
        /// </summary>
        public const string VORG = "VORG";
        
        /// <summary>
        /// <see href="https://learn.microsoft.com/en-us/typography/opentype/spec/vvar">Vertical Metrics Variations Table</see>
        /// </summary>
        public const string VVAR = "VVAR";
    }
}

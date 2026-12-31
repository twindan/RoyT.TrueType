# Roy-T.TrueType

*Current version: 0.3.0*, but this is a custom version that you have to build yourself.

A TrueType parser for reading, glyphIds, names, descriptions, and kerning information from TrueType fonts. Supports `.NetStandard 2.0`, `.Net 4.6.1` and higher.


You can directly add the upstream version of the library (0.2.0) to your project using [NuGet](https://www.nuget.org/packages/RoyT.TrueType/):

```
Install-Package RoyT.TrueType
```

(this is the upstream version).


For more information please visit my blog at http://roy-t.nl.

To learn more about the TrueType font format and terminology used here see the [Open Type specification](https://docs.microsoft.com/en-us/typography/opentype/spec/).


## Why choose this library?
- It can read the following tables of all fonts that exist in a standard Windows 10 installation:
    - [CMAP](https://learn.microsoft.com/en-us/typography/opentype/spec/cmap), character to glyph index mapping table
    - [COLR](https://learn.microsoft.com/en-us/typography/opentype/spec/colr), color glyph layers and paint graphs
    - [CPAL](https://learn.microsoft.com/en-us/typography/opentype/spec/cpal), color palettes, background preferences and label IDs
    - [CBLC](https://learn.microsoft.com/en-us/typography/opentype/spec/cblc), color bitmap sizes and glyph locations
    - [CBDT](https://learn.microsoft.com/en-us/typography/opentype/spec/cbdt), color bitmap images and glyph metrics
    - [sbix](https://learn.microsoft.com/en-us/typography/opentype/spec/sbix), bitmap graphics and glyph origins
    - [EBLC](https://learn.microsoft.com/en-us/typography/opentype/spec/eblc), embedded bitmap strikes and glyph locations
    - [EBDT](https://learn.microsoft.com/en-us/typography/opentype/spec/ebdt), packed glyph bitmaps, metrics and components
    - [EBSC](https://learn.microsoft.com/en-us/typography/opentype/spec/ebsc), substitute bitmap sizes and scaling metrics
    - [FVAR](https://learn.microsoft.com/en-us/typography/opentype/spec/fvar), variation axes and named instances
    - [AVAR](https://learn.microsoft.com/en-us/typography/opentype/spec/avar), normalized axis coordinate mappings
    - [CVAR](https://learn.microsoft.com/en-us/typography/opentype/spec/cvar), control value variations
    - [GVAR](https://learn.microsoft.com/en-us/typography/opentype/spec/gvar), glyph point variations
    - [GSUB](https://learn.microsoft.com/en-us/typography/opentype/spec/gsub), glyph substitution rules for scripts, languages and features
    - [GDEF](https://learn.microsoft.com/en-us/typography/opentype/spec/gdef), glyph classes, attachment points, ligature carets and mark sets
    - [JSTF](https://learn.microsoft.com/en-us/typography/opentype/spec/jstf), justification priorities and extender glyphs
    - [cvt](https://learn.microsoft.com/en-us/typography/opentype/spec/cvt), signed control values for hinting
    - [fpgm](https://learn.microsoft.com/en-us/typography/opentype/spec/fpgm), TrueType font program bytecode
    - [prep](https://learn.microsoft.com/en-us/typography/opentype/spec/prep), TrueType control value program bytecode
    - [MERG](https://learn.microsoft.com/en-us/typography/opentype/spec/merg), glyph merge classes and directional flags
    - [meta](https://learn.microsoft.com/en-us/typography/opentype/spec/meta), tagged metadata and language declarations
    - [VDMX](https://learn.microsoft.com/en-us/typography/opentype/spec/vdmx), vertical device metrics by aspect ratio and pixel height
    - [DSIG](https://learn.microsoft.com/en-us/typography/opentype/spec/dsig), digital signature records and PKCS#7 packets
    - [LTSH](https://learn.microsoft.com/en-us/typography/opentype/spec/ltsh), linear advance width thresholds by glyph ID
    - [gasp](https://learn.microsoft.com/en-us/typography/opentype/spec/gasp), grid-fitting and smoothing flags by pixel size
    - [hdmx](https://learn.microsoft.com/en-us/typography/opentype/spec/hdmx), per-glyph device widths by pixel size
    - [PCLT](https://learn.microsoft.com/en-us/typography/opentype/spec/pclt), PCL 5 printer font information
    - [MATH](https://learn.microsoft.com/en-us/typography/opentype/spec/math), mathematical layout constants, glyph adjustments and stretchable variants
    - [VORG](https://learn.microsoft.com/en-us/typography/opentype/spec/vorg), default and per-glyph vertical origins
    - [GPOS](https://learn.microsoft.com/en-us/typography/opentype/spec/gpos), glyph positioning, kerning pairs and mark anchors
    - [BASE](https://learn.microsoft.com/en-us/typography/opentype/spec/base), horizontal and vertical baselines and script extents
    - [loca](https://learn.microsoft.com/en-us/typography/opentype/spec/loca), offsets into the glyph data
    - [glyf](https://learn.microsoft.com/en-us/typography/opentype/spec/glyf), simple and composite TrueType glyphs
    - [CFF ](https://learn.microsoft.com/en-us/typography/opentype/spec/cff), Compact Font Format version 1 dictionaries and Type 2 programs
    - [CFF2](https://learn.microsoft.com/en-us/typography/opentype/spec/cff2), version 2 dictionaries, glyph programs and variation data
    - [STAT](https://learn.microsoft.com/en-us/typography/opentype/spec/stat), design axes and named style attributes
    - [SVG](https://learn.microsoft.com/en-us/typography/opentype/spec/svg), plain and gzip-compressed SVG glyph documents
    - [POST](https://learn.microsoft.com/en-us/typography/opentype/spec/post), PostScript metrics and glyph names
    - [MVAR](https://learn.microsoft.com/en-us/typography/opentype/spec/mvar), variations of font-wide metrics
    - [HVAR](https://learn.microsoft.com/en-us/typography/opentype/spec/hvar), variations of per-glyph horizontal metrics
    - [VVAR](https://learn.microsoft.com/en-us/typography/opentype/spec/vvar), variations of per-glyph vertical metrics
    - [KERN](https://learn.microsoft.com/en-us/typography/opentype/spec/kern), inter character spacing (kerning)
    - [NAME](https://learn.microsoft.com/en-us/typography/opentype/spec/name), multilingual strings for font names, styles, ...
    - [MAXP](https://learn.microsoft.com/en-us/typography/opentype/spec/maxp), memory requirements
    - [HMTX](https://learn.microsoft.com/en-us/typography/opentype/spec/hmtx), horizontal metrics table
    - [VMTX](https://learn.microsoft.com/en-us/typography/opentype/spec/vmtx), vertical metrics table
    - [HHEA](https://learn.microsoft.com/en-us/typography/opentype/spec/hhea), horizontal header table
    - [VHEA](https://learn.microsoft.com/en-us/typography/opentype/spec/vhea), vertical header table
    - [OS2](https://learn.microsoft.com/en-us/typography/opentype/spec/os2) OS/2 and Windows Metric Table

- It exposes both an easy to use API to directly get useful information from these tables, but also exposes the tables themselves so you add your own interpretation of the data
- It works on both `.Net Core` and `.Net 4.6.1` and higher by targetting `.Net standard 2.0`

## Limitations
- This library aims to read meta-information from .ttf files, it does not give you enough information to render glyphs yourself. For that you need OpenType and HarfBuzz.

## Missing tables

Each parsed table property on `TrueTypeFont` is nullable. A missing table returns `null`,
including `cmap`, `name`, `head` and `maxp`. Check `TableRecordEntries` for the raw directory.
If a companion table is missing, the dependent property also returns `null`. `hmtx` needs
`hhea` and `maxp`, `vmtx` needs `vhea` and `maxp`, `CBDT` needs `CBLC`, `loca` needs
`head` and `maxp`, `glyf` needs `loca`, `hdmx` and `sbix` need `maxp`, `EBDT` needs
`EBLC`, and `cvar` needs `fvar`.
Some older fonts have unsupported PCLT versions or device records too short for
the glyph count in `maxp`. The affected property is null in those cases.

## Reading device metrics and mathematical layout

```csharp
var behavior = font.GaspTable?.GetBehavior(16);
var pixelWidth = font.HdmxTable?.GetRecord(16)?.Widths[glyphId];
var printerTypeface = font.PcltTable?.Typeface;
var originY = font.VorgTable?.GetVertOriginY(glyphId);

if (font.MathTable is { } math)
{
    var axisHeight = math.Constants.AxisHeight.Value;
    var italicCorrection = math.GlyphInfo.ItalicsCorrectionInfo?.GetByGlyph(glyphId);
    var construction = math.Variants.Vertical.GetByGlyph(glyphId);
    var parts = construction?.Assembly?.Parts;
}
```

`GetBehavior` uses inclusive range limits. `GetRecord` requires an exact pixel
size. `GetVertOriginY` falls back to the font's default origin when no override
exists. MATH values expose device adjustments separately from design-unit values.

## Reading glyph data

```csharp
if (font.GlyfTable is { } glyf)
{
    var glyph = glyf.GetGlyph(glyphId);
    var points = glyph.Points;
    var ends = glyph.EndPointsOfContours;
    var components = glyph.Components;
}
else if (font.CffTable is { } cff)
{
    var name = cff.GetGlyphName(glyphId);
    var program = cff.CharStrings[glyphId];
    var localSubroutines = cff.GetFontDictionary(glyphId).LocalSubroutines;
}
else if (font.Cff2Table is { } cff2)
{
    var program = cff2.CharStrings[glyphId];
    var dictionary = cff2.GetFontDictionary(glyphId);
    var variationStore = cff2.VariationStore;
}
```

`GetGlyph` decodes one glyph on demand, even after the font stream closes.
Simple glyphs expose absolute point coordinates in font units. Composite glyphs
retain component references, placement arguments and transforms. A zero-length
glyph has no points or components.

For CID-keyed CFF fonts, `GetGlyphName` returns null and `Charset[glyphId]` gives
the CID. DICT operands retain their encoded order, including delta arrays.
The reader exposes Type 2 programs and TrueType instructions without executing them.
For CFF2, `PrivateDictionary` contains default operands. `Blends` associates their
variation deltas with an operator, operand index and variation data index.

## Inspecting color glyphs

A COLR version 1 font can include version 0 fallback layers. Check each glyph for a
version 1 paint first. If there is no paint, read the version 0 layers in drawing order.

```csharp
if (font.ColrTable is { } colr)
{
    if (colr.GetPaint(glyphId) is { } paint)
    {
        Console.WriteLine(paint.GetType().Name);
    }
    else
    {
        foreach (var layer in colr.GetLayers(glyphId))
        {
            var color = layer.UsesForeground ? "foreground" : $"palette entry {layer.PaletteIndex}";
            Console.WriteLine($"Glyph {layer.GlyphId} uses {color}");
        }
    }
}
```

`PaintColrLayers` selects `NumLayers` entries starting at `FirstLayerIndex` in `colr.LayerList`.
`PaintColrGlyph` refers to another root via `colr.GetPaint`.

## Resolving palette colors

The same COLR glyph can use different CPAL palettes. For example, the first gradient
in Bungee Spice's capital A uses entry 0 followed by entry 1. This example lists the
default palette's colors in RGBA order.

```csharp
var font = TrueTypeFont.FromFile("BungeeSpice-Regular.ttf");
if (font.CpalTable is { } cpal)
{
    foreach (var color in cpal.DefaultPalette.Colors)
    {
        Console.WriteLine($"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}{color.Alpha:X2}");
    }
}
```

Use `cpal.Palettes[1]` to select the second palette. For a COLR gradient stop, call
`palette.GetColor(stop.PaletteIndex, stop.Alpha, foreground)` to apply the stop opacity.
The optional `foreground` is a `ColorRecord` supplied by the caller for index `0xFFFF`.
The method returns `null` for an unavailable foreground or an out-of-range entry.
Version 1 palettes can also provide background flags and label IDs for use with `NameHelper.GetName`.

## Extracting a color emoji

```csharp
using RoyT.TrueType;
using RoyT.TrueType.Helpers;
using System.IO;

var font = TrueTypeFont.FromFile("NotoColorEmoji.ttf");
var glyphId = GlyphHelper.GetGlyphIndex(0x1F600, font);
if (glyphId != 0 && font.CbdtTable is { } cbdt && cbdt.TryGetBitmap(glyphId, out var bitmap) && bitmap.IsPng)
{
    File.WriteAllBytes("grinning-face.png", bitmap.ImageData);
}
```

Each strike contains bitmaps for one pixel size. By default, the reader selects the first
strike containing the glyph. To choose a size, inspect `font.CblcTable.Strikes` and pass its
zero-based index to `TryGetBitmap(glyphId, strikeIndex, out var bitmap)`.
Formats 17, 18 and 19 return the original PNG bytes. Other supported formats expose packed
pixels or component records. The example looks up one Unicode code point at a time.

## Reading standard and embedded bitmaps

```csharp
var glyphId = GlyphHelper.GetGlyphIndex('A', font);
if (font.SbixTable is { } sbix && sbix.TryGetBitmap(glyphId, out var graphic))
{
    var type = graphic.GraphicType;
    var bytes = graphic.ImageData;
}

if (font.EbdtTable is { } ebdt && ebdt.TryGetBitmap(glyphId, out var embedded))
{
    var metrics = embedded.Metrics;
    var pixels = embedded.ImageData;
    var components = embedded.Components;
}
var scale = font.EbscTable?.GetScale(16, 16);
```

Both lookups also accept a zero-based strike index. The sbix reader follows
`dupe` references within the strike and preserves the requested glyph's origin.
Graphic tags retain all four characters, including the space in `png `.

EBLC provides strike sizes and bit depths. EBDT formats 1 and 6 align each row
to a byte boundary, while formats 2, 5 and 7 pack rows continuously. Formats
8 and 9 expose component references. EBSC supplies substitute sizes and line
metrics for the requested size. The caller handles image scaling.

## Reading Wingdings thresholds and signatures

```csharp
var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "wingding.ttf");
var font = TrueTypeFont.FromFile(path);
var thresholds = font.LtshTable?.YPixels;
var records = font.DsigTable?.SignatureRecords;
```

Index `thresholds` by glyph ID to find the minimum vertical pixels per em at which
the advance width can be assumed to scale linearly. Check the index against the
LTSH count, which can differ from the glyph count in some fonts.

For a format 1 record, `Signature` contains the PKCS#7 packet and `Block` includes
the block header. The parser does not verify signatures. When reading a collection,
`CollectionDsigTable` holds the shared collection signature separately from each
font's `DsigTable`.

## Reading metadata and merge rules

```csharp
var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "consola.ttf");
var font = TrueTypeFont.FromFile(path);
var designLanguages = font.MetaTable?.DesignLanguages;
var supportedLanguages = font.MetaTable?.SupportedLanguages;
var maps = font.MetaTable?.DataMaps;
var flags = font.MergTable?.GetMergeFlags(1, 2);
```

Each data map preserves the original bytes, including private binary metadata.
Pass glyph IDs in logical order to `GetMergeFlags`. The result includes flags for
both visual directions.

## Reading justification and hinting data

```csharp
var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
var font = TrueTypeFont.FromFile(path);
var arabic = font.JstfTable?.Scripts.FirstOrDefault(s => s.ScriptTag == "arab");
var extenders = arabic?.ExtenderGlyphs;
var controlValues = font.CvtTable?.Values;
var instructions = font.FpgmTable?.Instructions;
var controlValueProgram = font.PrepTable?.Instructions;
var metrics = font.VdmxTable?.GetGroup(96, 96)?.GetMetrics(12);
```

JSTF priorities list GSUB and GPOS lookup indices to enable or disable during shrinkage
and extension. Each priority can also contain its own maximum positioning adjustments.
The library exposes both programs as instruction bytes without executing them.

`GetGroup` selects the first matching device aspect ratio. `GetMetrics` returns the
vertical limits in pixels for an exact pixels-per-em height, or `null` if the group
has no record for that height.

## Inspecting glyph layout

```csharp
var glyphId = checked((ushort)GlyphHelper.GetGlyphIndex('A', font));
var glyphClass = font.GdefTable?.GetGlyphClass(glyphId);
var baselines = font.BaseTable?.HorizontalAxis?.BaselineTags;
if (font.LocaTable is { } loca)
{
    Console.WriteLine($"Offset in glyf: {loca.Offsets[glyphId]}, length: {loca.GetGlyphLength(glyphId)}");
}
```

GPOS uses the same script, language and feature indices as GSUB within its own lists.
Follow the selected feature's lookup indices into `font.GposTable.Lookups`. For a
`PairAdjustment` subtable, `GetPair(leftGlyphId, rightGlyphId)` handles both explicit
pairs and class pairs. The result describes one rule. A shaping engine selects and
applies the relevant rules in context. Variation indices in GPOS refer to the GDEF
variation store.

## Inspecting glyph substitutions

GSUB stores ordered lists. A language system selects features by index, and each feature
references lookups. Several features can share a tag. This example lists the contextual
alternate lookups for Hasklig's default script and language.

```csharp
var gsub = TrueTypeFont.FromFile("Hasklig-Medium.otf").GsubTable;
if (gsub?.Scripts.FirstOrDefault(s => s.ScriptTag == "DFLT")?.DefaultLanguageSystem is not { } language)
{
    return;
}

foreach (var index in language.FeatureIndices)
{
    var feature = gsub.Features[index];
    if (feature.FeatureTag == "calt")
    {
        foreach (var lookupIndex in feature.LookupListIndices)
        {
            Console.WriteLine(gsub.Lookups[lookupIndex].LookupType);
        }
    }
}
```

The parser exposes all eight GSUB lookup types and version 1.1 feature variations.
`Coverage.GetIndex(glyphId)` returns the index into a subtable's records, or -1 for an
uncovered glyph. `SingleSubstitution.TrySubstitute` resolves a single glyph. Applying a
sequence of contextual rules to text requires a shaping engine.

## Reading SVG glyphs

```csharp
var font = TrueTypeFont.FromFile("Hasklig-Medium.otf");
if (font.SvgTable is { } table && table.TryGetDocument(1561, out var svg))
{
    Console.WriteLine(svg);
}
```

The result is the complete UTF-8 document decoded as a string. A document can describe multiple
glyphs. Look for the element whose ID is `glyph` followed by the decimal glyph ID, such as
`glyph1561`. The parser does not render the markup.

## Reading metric variations

MVAR, HVAR and VVAR return unrounded adjustments in font units. Add the adjustment to the base metric.
Pass user values to `NormalizeCoordinates` in `font.FvarTable.Axes` order. It clamps values to the
supported ranges, normalizes around the axis defaults and applies any `avar` mappings.
For the Google Sans test font, the axes are optical size, weight and grade.

```csharp
var coordinates = font.NormalizeCoordinates(new[] { 17f, 400f, 0f });
var xHeightDelta = font.MvarTable?.GetDelta("xhgt", coordinates) ?? 0f;

if (font.HvarTable is { } horizontal)
{
    var index = horizontal.GetAdvanceWidthIndex(glyphId);
    var advanceWidthDelta = horizontal.ItemVariationStore.GetDelta(index, coordinates);
}

if (font.VvarTable is { } vertical)
{
    var index = vertical.GetAdvanceHeightIndex(glyphId);
    var advanceHeightDelta = vertical.ItemVariationStore.GetDelta(index, coordinates);
}
```

Missing metrics return zero. For left and right side bearings, use
`LsbMapping.GetIndex(glyphId)` or `RsbMapping.GetIndex(glyphId)` on the horizontal table.
For top and bottom side bearings or vertical origins, use
`TsbMapping.GetIndex(glyphId)`, `BsbMapping.GetIndex(glyphId)` or `VOrgMapping.GetIndex(glyphId)` on the vertical table.

## Reading glyph and control value variations

`font.GvarTable.GetGlyphVariations(glyphId)` decodes the requested glyph on demand. Each tuple
exposes its peak, optional intermediate region, point numbers, X adjustments (`Deltas`) and
Y adjustments (`YDeltas`). Only explicit adjustments are returned. Inferring omitted points
requires the glyph outline.

`font.CvarTable.Variations` uses the same structure. Here `PointNumbers` contains control value
indices and `Deltas` contains their adjustments. In both tables, an empty point list means
the deltas apply to all points or control values in order.

## Supported Cmap formats
[Reference](https://docs.microsoft.com/en-us/typography/opentype/spec/cmap)

| Subtable format | supported/unsupported | remarks |
|--- | --- | --- |
| Segmented mapping to delta values | supported | Most common |
| Trimmed table mapping | supported | |
| Segmented coverage | supported | |
| Byte encoding table | supported | Least common |
| High-byte mapping through table | unsupported | I have not seeen a font that uses this yet, samples welcome |
| Mixed 16-bit and 32-bit coverage | unsupported | I have not seeen a font that uses this yet, samples welcome |
| Trimmed array | unsupported | I have not seeen a font that uses this yet, samples welcome |
| Many-to-one range mappings | unsupported | I have not seeen a font that uses this yet, samples welcome |
| Unicode Variation Sequences | unsupported | Specifies variations of a single glyph |


## Usage example

```csharp
var font = TrueTypeFont.FromFile(@"C:\Windows\Fonts\arial.ttf");

// Using the helper functions
var glyphIndex = GlyphHelper.GetGlyphIndex('A', font);  // 36
var horizontalKerning = KerningHelper.GetHorizontalKerning('A', 'W', font);   // -76
var name = NameHelper.GetName(NameId.FontSubfamilyName, new CultureInfo("nl-NL"), font); // Standaard

// Diving in deep yourself to get some specific information is also possible
if (font.KernTable?.SubtableCount > 0)
{
    var leftCode = GlyphHelper.GetGlyphIndex(left, font);
    var rightCode = GlyphHelper.GetGlyphIndex(right, font);

    foreach (var subTable in font.KernTable.Subtables)
    {
        if (subTable.Format0 != null && subTable.Direction == Direction.Vertical
            && subTable.Values == Values.Kerning)
        {
            var pair = new KerningPair((ushort)leftCode, (ushort)rightCode);

            if (subTable.Format0.Map.TryGetValue(pair, out var value))
            {
                // Do something
            }
        }
    }
}
```
## Test fonts

A few fonts are used for testing.

* [Google Sans](https://fonts.google.com/specimen/Google+Sans) for various tables. OFL-1.1 license.
* [NotoColorEmoji](https://github.com/googlefonts/noto-emoji) for bitmap tables. OFL-1.1 license.
* [Hasklig](https://github.com/i-tu/Hasklig) for SVG tables. OFL-1.1 license.
* [BungeeSpice-Regular](https://fonts.google.com/specimen/Bungee+Spice) for COLR and CPAL tables. OFL-1.1 license.
* `TestFont-Regular-sbix.ttf` generated with FontLab 8 for sbix.
* `Fake-Bitmap.ttf` and `FakeCFF2.otf` generated with FontTools for the embedded bitmap and CFF2 tables.

using RoyT.TrueType.Tables.Gsub;
using System;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        private CoverageTable ReadCoverage(int origin, int field, bool wide = false, int? pairSetCount = null)
        {
            int start = Offset(origin, field, wide);
            if (coverages.TryGetValue(start, out var coverage))
            {
                return coverage;
            }

            var format = U16(start);
            if (format == 1)
            {
                var glyphs = Values(start + 2);
                coverage = new() { Format = format, GlyphIds = glyphs, GlyphCount = glyphs.Length };
            }
            else if (format == 2)
            {
                var ranges = ReadRanges(start, coverage: true);
                // Code2000 leaves all start indices zero in some GPOS pair lookups.
                // Infer them only when there is exactly one pair set per covered glyph.
                bool inferIndices = !Strict && pairSetCount.HasValue && ranges.Length > 1 &&
                    Array.TrueForAll(ranges, range => range.Value == 0);
                int count = 0;
                for (int i = 0; i < ranges.Length; i++)
                {
                    var range = ranges[i];
                    if (range.Value != count)
                    {
                        if (Strict)
                            throw new InvalidDataException("Invalid layout coverage index");

                        if (!inferIndices)
                        {
                            count = ValidatePermutedCoverage(ranges);
                            break;
                        }

                        if (count >= pairSetCount)
                            throw new InvalidDataException("Invalid layout coverage index");

                        ranges[i] = new GlyphRange
                        {
                            StartGlyphId = range.StartGlyphId,
                            EndGlyphId = range.EndGlyphId,
                            Value = (ushort)count,
                        };
                    }

                    count += range.EndGlyphId - range.StartGlyphId + 1;
                }

                if (inferIndices && count != pairSetCount)
                    throw new InvalidDataException("Invalid layout coverage index");

                coverage = new() { Format = format, Ranges = ranges, GlyphCount = count };
            }
            else
            {
                throw new InvalidDataException("Unknown layout coverage format");
            }

            coverages.Add(start, coverage);
            return coverage;
        }

        private static int ValidatePermutedCoverage(GlyphRange[] ranges)
        {
            // Charis SIL 4.100 stores records in a different order from the glyphs.
            // Check that every index occurs exactly once without changing glyph lookup order.
            var byIndex = (GlyphRange[])ranges.Clone();
            Array.Sort(byIndex, (a, b) => a.Value.CompareTo(b.Value));
            int count = 0;
            foreach (var range in byIndex)
            {
                if (range.Value != count)
                    throw new InvalidDataException("Invalid layout coverage index");
                count += range.EndGlyphId - range.StartGlyphId + 1;
            }
            return count;
        }

        private GlyphRange[] ReadRanges(int start, bool coverage = false, bool deferOrderCheck = false)
        {
            int previous = -1;
            return ReadArray(start + 4, U16(start + 2), 6, p =>
            {
                var first = U16(p);
                var last = U16(p + 2);
                // Inter repeats a boundary glyph in two coverage slots. Keep both
                // slots so subsequent substitution indices stay aligned.
                if (!deferOrderCheck && (first < previous || (first == previous && !coverage) || first > last))
                {
                    throw new InvalidDataException("Invalid layout glyph range");
                }

                previous = last;
                return new GlyphRange { StartGlyphId = first, EndGlyphId = last, Value = U16(p + 4) };
            });
        }

        private ClassDefinition? ReadClassDef(int origin, int field, bool deferOrderCheck = false)
        {
            if (U16(field) == 0)
            {
                return null;
            }

            int start = Offset(origin, field);
            if (!classes.TryGetValue(start, out var definition))
            {
                definition = U16(start) switch
                {
                    1 => new() { Format = 1, StartGlyphId = U16(start + 2), ClassValues = Values(start + 4) },
                    2 => new() { Format = 2, Ranges = ReadRanges(start, deferOrderCheck: deferOrderCheck) },
                    _ => throw new InvalidDataException("Unknown layout class definition format"),
                };
                classes.Add(start, definition);
            }

            return definition;
        }

        private SubstitutionSubtable ReadSubtable(ushort type, int start)
        {
            if (!subtables.TryGetValue((type, start), out var subtable))
            {
                subtable = ParseSubtable(type, start);
                subtables.Add((type, start), subtable);
            }

            return subtable;
        }

        private SubstitutionSubtable ParseSubtable(ushort type, int start)
        {
            var format = U16(start);
            if (type == 7 && format == 1)
            {
                var target = U16(start + 2);
                if (target == 7)
                {
                    throw new InvalidDataException("Nested GSUB extension lookup");
                }

                var subtable = ReadSubtable(target, Offset(start, start + 4, true));
                return new ExtensionSubstitution
                {
                    Format = format,
                    ExtensionLookupType = target,
                    Coverage = subtable.Coverage,
                    Subtable = subtable,
                };
            }

            if ((type == 5 || type == 6) && format >= 1 && format <= 3)
            {
                return ReadContext(start, format, type == 6);
            }

            if (type < 1 || (type > 4 && type != 8) || (format != 1 && !(type == 1 && format == 2)))
            {
                return new UnsupportedSubstitution { Format = format };
            }

            var coverage = ReadCoverage(start, start + 2);
            if (type == 1 && format == 1)
            {
                return new SingleSubstitution
                {
                    Format = format,
                    Coverage = coverage,
                    DeltaGlyphId = unchecked((short)U16(start + 4)),
                    SubstituteGlyphIds = Array.Empty<ushort>(),
                };
            }

            int position = start + 4;
            if (type == 8)
            {
                var backtrack = ReadCoverages(start, ref position);
                var lookahead = ReadCoverages(start, ref position);
                CheckCount(coverage, position);
                return new ReverseChainingSubstitution
                {
                    Format = format,
                    Coverage = coverage,
                    BacktrackCoverages = backtrack,
                    LookaheadCoverages = lookahead,
                    SubstituteGlyphIds = Values(position),
                };
            }

            CheckCount(coverage, position);
            ushort[][] ReadSequences() =>
                ReadArray(start + 6, coverage.GlyphCount, 2, p => Values(Offset(start, p)));

            return type switch
            {
                1 => new SingleSubstitution { Format = format, Coverage = coverage, SubstituteGlyphIds = Values(position) },
                2 => new MultipleSubstitution { Format = format, Coverage = coverage, Sequences = ReadSequences() },
                3 => new AlternateSubstitution { Format = format, Coverage = coverage, AlternateSets = ReadSequences() },
                _ => new LigatureSubstitution
                {
                    Format = format,
                    Coverage = coverage,
                    LigatureSets = ReadArray(start + 6, coverage.GlyphCount, 2, p => ReadLigatureSet(Offset(start, p))),
                },
            };
        }

        private void CheckCount(CoverageTable coverage, int position)
        {
            if (U16(position) != coverage.GlyphCount)
            {
                throw new InvalidDataException("GSUB substitution count does not match coverage");
            }
        }

        private Ligature[] ReadLigatureSet(int start)
        {
            return ReadArray(start + 2, U16(start), 2, p =>
            {
                int ligature = Offset(start, p);
                return new Ligature
                {
                    LigatureGlyphId = U16(ligature),
                    ComponentGlyphIds = ReadArray(ligature + 4, U16(ligature + 2) - 1, 2, U16),
                };
            });
        }
    }
}

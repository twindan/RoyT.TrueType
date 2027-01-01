using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Gpos;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        internal GposTable ReadGpos()
        {
            if (U16(0) != 1) throw new NotSupportedException("Unsupported GPOS version");
            ushort minor = U16(2);
            if (minor == 0 && data.Length == 10 && U16(4) == 0 && U16(6) == 0 && U16(8) == 0)
                return new() { MajorVersion = 1 };

            var lists = ReadLists(minor);
            return new()
            {
                MajorVersion = 1, MinorVersion = minor,
                Scripts = lists.Scripts, Features = lists.Features, FeatureVariations = lists.Variations,
                Lookups = ReadPositioningLookups(lists.Lookups),
            };
        }

        private PositioningLookup[] ReadPositioningLookups(int list)
        {
            return ReadArray(list + 2, U16(list), 2, p =>
            {
                int start = Offset(list, p);
                var type = U16(start);
                var flags = U16(start + 2);
                int count = U16(start + 4);
                return new PositioningLookup(type, flags,
                    (flags & 0x10) == 0 ? null : U16(start + 6 + count * 2),
                    ReadArray(start + 6, count, 2, q => ReadPosition(type, Offset(start, q))));
            });
        }

        private readonly Dictionary<(ushort, int), PositioningSubtable> positions = new();

        private PositioningSubtable ReadPosition(ushort type, int p)
        {
            if (positions.TryGetValue((type, p), out var cached)) return cached;
            var format = U16(p);
            if (type == 9 && format == 1)
            {
                var target = U16(p + 2);
                if (target == 9) throw new InvalidDataException("Nested GPOS extension");
                return positions[(type, p)] = new ExtensionPositioning(target, ReadPosition(target, Offset(p, p + 4, true)));
            }

            if (type is 7 or 8 && format is >= 1 and <= 3)
                return positions[(type, p)] = new ContextPositioning(ReadContext(p, format, type == 8));

            if (type is < 1 or > 6 || (format != 1 && !(format == 2 && type <= 2)))
                return new UnsupportedPositioning(format);

            int? pairSetCount = type == 2 && format == 1 ? U16(p + 8) : null;
            var coverage = ReadCoverage(p, p + 2, pairSetCount: pairSetCount);
            return positions[(type, p)] = type switch
            {
                1 => new SingleAdjustment(format, coverage, ReadSingles(p, format)),
                2 => ReadPairs(p, format, coverage),
                3 => new CursivePositioning(coverage, ReadArray(p + 6, U16(p + 4), 4,
                    q => new EntryExit(Optional(p, q, ReadAnchor), Optional(p, q + 2, ReadAnchor)))),
                _ => ReadMarks(p, type, coverage),
            };
        }

        private static int ValueSize(int mask)
        {
            if (mask > 255) throw new InvalidDataException("Invalid GPOS value format");
            int size = 0;
            for (; mask != 0; mask &= mask - 1) size += 2;
            return size;
        }

        private ValueRecord? ReadValue(int origin, int p, ushort mask)
        {
            if (mask == 0) return null;
            short Field(int bit)
            {
                if ((mask & bit) == 0) return 0;
                p += 2;
                return I16(p - 2);
            }

            DeviceTable? Device(int bit)
            {
                if ((mask & bit) == 0) return null;
                p += 2;
                return Optional(origin, p - 2, ReadDevice);
            }

            return new(Field(1), Field(2), Field(4), Field(8), Device(16), Device(32), Device(64), Device(128));
        }

        private ValueRecord?[] ReadSingles(int p, ushort format)
        {
            var mask = U16(p + 4);
            return ReadArray(p + (format == 1 ? 6 : 8), format == 1 ? 1 : U16(p + 6),
                ValueSize(mask), q => ReadValue(p, q, mask));
        }

        private PairAdjustment ReadPairs(int p, ushort format, CoverageTable coverage)
        {
            var first = U16(p + 4);
            var second = U16(p + 6);
            int size = ValueSize(first);
            int stride = size + ValueSize(second);
            PairValue Pair(int origin, int q, ushort glyph) =>
                new(glyph, ReadValue(origin, q, first), ReadValue(origin, q + size, second));

            if (format == 1)
            {
                return new(format, coverage)
                {
                    PairSets = ReadArray(p + 10, U16(p + 8), 2, field =>
                    {
                        int set = Offset(p, field);
                        return ReadArray(set + 2, U16(set), stride + 2, q => Pair(set, q + 2, U16(q)));
                    }),
                };
            }

            int rows = U16(p + 12), columns = U16(p + 14);
            if (stride == 0) return new(format, coverage);
            int rowSize = columns * stride;
            return new(format, coverage)
            {
                ClassDef1 = ReadClassDef(p, p + 8),
                ClassDef2 = ReadClassDef(p, p + 10),
                PairSets = ReadArray(p + 16, rows, rowSize, row =>
                    ReadArray(row, columns, stride, q => Pair(p, q, (ushort)((q - row) / stride)))),
            };
        }

        private readonly Dictionary<int, Anchor> anchors = new();

        private Anchor ReadAnchor(int p)
        {
            if (anchors.TryGetValue(p, out var cached)) return cached;
            short x = I16(p + 2), y = I16(p + 4);
            return anchors[p] = U16(p) switch
            {
                1 => new(1, x, y),
                2 => new(2, x, y, U16(p + 6)),
                3 => new(3, x, y, null, Optional(p, p + 6, ReadDevice), Optional(p, p + 8, ReadDevice)),
                _ => throw new InvalidDataException("Invalid GPOS anchor format"),
            };
        }

        private MarkPositioning ReadMarks(int p, ushort type, CoverageTable coverage)
        {
            var targetCoverage = ReadCoverage(p, p + 4);
            var count = U16(p + 6);
            int marks = Offset(p, p + 8), targets = Offset(p, p + 10);
            var records = ReadArray(marks + 2, U16(marks), 4,
                q => new MarkRecord(U16(q), ReadAnchor(Offset(marks, q + 2))));
            Anchor?[] Row(int origin, int row) =>
                ReadArray(row, count, 2, q => Optional(origin, q, ReadAnchor));

            var attachments = ReadArray(targets + 2, U16(targets), type == 5 ? 2 : count * 2, q =>
            {
                if (type != 5) return new AttachmentTarget([Row(targets, q)]);
                int ligature = Offset(targets, q);
                return new AttachmentTarget(ReadArray(ligature + 2, U16(ligature), count * 2,
                    row => Row(ligature, row)));
            });
            return new(coverage, targetCoverage, count, records, attachments);
        }
    }
}

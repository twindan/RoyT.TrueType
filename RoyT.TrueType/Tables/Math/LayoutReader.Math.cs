using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Mathematics;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        internal MathTable ReadMath()
        {
            var major = U16(0);
            var minor = U16(2);
            if (major != 1) throw new NotSupportedException($"Unsupported MATH version {major}.{minor}");

            return new(major, minor, ReadMathConstants(Offset(0, 4)),
                ReadMathGlyphInfo(Offset(0, 6)), ReadMathVariants(Offset(0, 8)));
        }

        private MathValueRecord ReadMathValue(int origin, int p)
            => new(I16(p), Optional(origin, p + 2, ReadDevice));

        private MathConstants ReadMathConstants(int p) => new()
        {
            ScriptPercentScaleDown = I16(p),
            ScriptScriptPercentScaleDown = I16(p + 2),
            DelimitedSubFormulaMinHeight = U16(p + 4),
            DisplayOperatorMinHeight = U16(p + 6),
            MathLeading = ReadMathValue(p, p + 8),
            AxisHeight = ReadMathValue(p, p + 12),
            AccentBaseHeight = ReadMathValue(p, p + 16),
            FlattenedAccentBaseHeight = ReadMathValue(p, p + 20),
            SubscriptShiftDown = ReadMathValue(p, p + 24),
            SubscriptTopMax = ReadMathValue(p, p + 28),
            SubscriptBaselineDropMin = ReadMathValue(p, p + 32),
            SuperscriptShiftUp = ReadMathValue(p, p + 36),
            SuperscriptShiftUpCramped = ReadMathValue(p, p + 40),
            SuperscriptBottomMin = ReadMathValue(p, p + 44),
            SuperscriptBaselineDropMax = ReadMathValue(p, p + 48),
            SubSuperscriptGapMin = ReadMathValue(p, p + 52),
            SuperscriptBottomMaxWithSubscript = ReadMathValue(p, p + 56),
            SpaceAfterScript = ReadMathValue(p, p + 60),
            UpperLimitGapMin = ReadMathValue(p, p + 64),
            UpperLimitBaselineRiseMin = ReadMathValue(p, p + 68),
            LowerLimitGapMin = ReadMathValue(p, p + 72),
            LowerLimitBaselineDropMin = ReadMathValue(p, p + 76),
            StackTopShiftUp = ReadMathValue(p, p + 80),
            StackTopDisplayStyleShiftUp = ReadMathValue(p, p + 84),
            StackBottomShiftDown = ReadMathValue(p, p + 88),
            StackBottomDisplayStyleShiftDown = ReadMathValue(p, p + 92),
            StackGapMin = ReadMathValue(p, p + 96),
            StackDisplayStyleGapMin = ReadMathValue(p, p + 100),
            StretchStackTopShiftUp = ReadMathValue(p, p + 104),
            StretchStackBottomShiftDown = ReadMathValue(p, p + 108),
            StretchStackGapAboveMin = ReadMathValue(p, p + 112),
            StretchStackGapBelowMin = ReadMathValue(p, p + 116),
            FractionNumeratorShiftUp = ReadMathValue(p, p + 120),
            FractionNumeratorDisplayStyleShiftUp = ReadMathValue(p, p + 124),
            FractionDenominatorShiftDown = ReadMathValue(p, p + 128),
            FractionDenominatorDisplayStyleShiftDown = ReadMathValue(p, p + 132),
            FractionNumeratorGapMin = ReadMathValue(p, p + 136),
            FractionNumDisplayStyleGapMin = ReadMathValue(p, p + 140),
            FractionRuleThickness = ReadMathValue(p, p + 144),
            FractionDenominatorGapMin = ReadMathValue(p, p + 148),
            FractionDenomDisplayStyleGapMin = ReadMathValue(p, p + 152),
            SkewedFractionHorizontalGap = ReadMathValue(p, p + 156),
            SkewedFractionVerticalGap = ReadMathValue(p, p + 160),
            OverbarVerticalGap = ReadMathValue(p, p + 164),
            OverbarRuleThickness = ReadMathValue(p, p + 168),
            OverbarExtraAscender = ReadMathValue(p, p + 172),
            UnderbarVerticalGap = ReadMathValue(p, p + 176),
            UnderbarRuleThickness = ReadMathValue(p, p + 180),
            UnderbarExtraDescender = ReadMathValue(p, p + 184),
            RadicalVerticalGap = ReadMathValue(p, p + 188),
            RadicalDisplayStyleVerticalGap = ReadMathValue(p, p + 192),
            RadicalRuleThickness = ReadMathValue(p, p + 196),
            RadicalExtraAscender = ReadMathValue(p, p + 200),
            RadicalKernBeforeDegree = ReadMathValue(p, p + 204),
            RadicalKernAfterDegree = ReadMathValue(p, p + 208),
            RadicalDegreeBottomRaisePercent = I16(p + 212),
        };

        private MathGlyphInfo ReadMathGlyphInfo(int p) => new(
            Optional(p, p, ReadMathValues),
            Optional(p, p + 2, ReadMathValues),
            U16(p + 4) == 0 ? null : ReadCoverage(p, p + 4),
            Optional(p, p + 6, ReadMathKernInfo));

        private CoverageTable MathCoverage(int origin, int field, int count)
        {
            if (count == 0 && U16(field) == 0) return new();
            var coverage = ReadCoverage(origin, field);
            if (coverage.GlyphCount != count) throw new InvalidDataException("MATH coverage count mismatch");
            return coverage;
        }

        private MathGlyphMap<MathValueRecord> ReadMathValues(int p)
        {
            int count = U16(p + 2);
            return new(MathCoverage(p, p, count),
                ReadArray(p + 4, count, 4, q => ReadMathValue(p, q)));
        }

        private MathGlyphMap<MathKernInfoRecord> ReadMathKernInfo(int p)
        {
            int count = U16(p + 2);
            var cache = new Dictionary<int, MathKern>();
            MathKern ReadKern(int start)
            {
                if (cache.TryGetValue(start, out var kern)) return kern;
                int heights = U16(start);
                return cache[start] = new(
                    ReadArray(start + 2, heights, 4, q => ReadMathValue(start, q)),
                    ReadArray(start + 2 + heights * 4, heights + 1, 4, q => ReadMathValue(start, q)));
            }

            return new(MathCoverage(p, p, count),
                ReadArray(p + 4, count, 8, q => new MathKernInfoRecord(
                    Optional(p, q, ReadKern), Optional(p, q + 2, ReadKern),
                    Optional(p, q + 4, ReadKern), Optional(p, q + 6, ReadKern))));
        }

        private MathVariants ReadMathVariants(int p)
        {
            var constructions = new Dictionary<int, MathGlyphConstruction>();
            var assemblies = new Dictionary<int, GlyphAssembly>();
            GlyphAssembly ReadAssembly(int start)
            {
                if (assemblies.TryGetValue(start, out var assembly)) return assembly;
                return assemblies[start] = new(ReadMathValue(start, start),
                    ReadArray(start + 6, U16(start + 4), 10, q => new GlyphPart(
                        U16(q), U16(q + 2), U16(q + 4), U16(q + 6), (GlyphPartFlags)U16(q + 8))));
            }

            MathGlyphConstruction ReadConstruction(int field)
            {
                int start = Offset(p, field);
                if (constructions.TryGetValue(start, out var construction)) return construction;
                return constructions[start] = new(Optional(start, start, ReadAssembly),
                    ReadArray(start + 4, U16(start + 2), 4, q => new MathGlyphVariantRecord(U16(q), U16(q + 2))));
            }

            int vertical = U16(p + 6), horizontal = U16(p + 8);
            return new(U16(p),
                new(MathCoverage(p, p + 2, vertical), ReadArray(p + 10, vertical, 2, ReadConstruction)),
                new(MathCoverage(p, p + 4, horizontal), ReadArray(p + 10 + 2 * vertical, horizontal, 2, ReadConstruction)));
        }
    }
}

using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Gsub;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class GsubTableTest
    {
        [Fact]
        public void ShouldFollowGoogleSansLatinFeatureToExtensionLigature()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf");
            var table = TrueTypeFont.FromFile(path).GsubTable;
            Assert.Equal(1, table.MajorVersion);
            Assert.Equal(0, table.MinorVersion);
            Assert.Equal(23, table.Scripts.Count);
            Assert.Equal(171, table.Features.Count);
            Assert.Equal(807, table.Lookups.Count);

            var latin = table.Scripts.Single(s => s.ScriptTag == "latn");
            Assert.Contains(latin.LanguageSystems, l => l.LanguageTag == "AZE ");
            var liga = latin.DefaultLanguageSystem.FeatureIndices.Select(i => table.Features[i])
                .Single(f => f.FeatureTag == "liga");
            var lookup = table.Lookups[Assert.Single(liga.LookupListIndices)];
            Assert.Equal(7, lookup.LookupType);
            var extension = Assert.IsType<ExtensionSubstitution>(lookup.Subtables[0]);
            Assert.Equal(4, extension.ExtensionLookupType);
            var ligatures = Assert.IsType<LigatureSubstitution>(extension.Subtable);
            var ligature = ligatures.LigatureSets[ligatures.Coverage.GetIndex(57)][0];
            Assert.Equal(17, ligature.ComponentGlyphIds.Count);
            Assert.Equal(2133, ligature.LigatureGlyphId);

            var context = Assert.IsType<ContextSubstitution>(table.Lookups[381].Subtables[0]);
            var rule = context.RuleSets[0][0];
            Assert.Equal(4824, Assert.Single(rule.InputSequence));
            Assert.Equal(382, Assert.Single(rule.LookupRecords).LookupListIndex);
            Assert.Equal((ushort)1, table.Lookups[94].MarkFilteringSet);
            Assert.DoesNotContain(table.Lookups.SelectMany(l => l.Subtables), s =>
                s is UnsupportedSubstitution || s is ExtensionSubstitution { Subtable: UnsupportedSubstitution });
        }

        [Fact]
        public void ShouldReadHaskligLanguageFeaturesAndContextualSubstitutions()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "Hasklig-Medium.otf");
            var table = TrueTypeFont.FromFile(path).GsubTable;
            Assert.Equal(6, table.Scripts.Count);
            Assert.Equal(345, table.Features.Count);
            Assert.Equal(111, table.Lookups.Count);
            Assert.Equal(10, table.Features.Count(f => f.FeatureTag == "calt"));
            var language = table.Scripts[0].DefaultLanguageSystem;
            Assert.Null(language.RequiredFeatureIndex);
            var feature = table.Features[language.FeatureIndices[0]];
            Assert.Equal("calt", feature.FeatureTag);
            Assert.Equal(33, feature.LookupListIndices[0]);

            var single = Assert.IsType<SingleSubstitution>(table.Lookups[0].Subtables[0]);
            Assert.True(single.TrySubstitute(28, out var replacement));
            Assert.Equal(542, replacement);
            Assert.False(single.TrySubstitute(0, out _));

            var context = Assert.IsType<ContextSubstitution>(table.Lookups[16].Subtables[0]);
            Assert.Equal(3, context.Format);
            Assert.Equal(0, Assert.Single(context.InputCoverages).GetIndex(95));
            var action = Assert.Single(context.LookupRecords);
            Assert.Equal(0, action.SequenceIndex);
            var multiple = Assert.IsType<MultipleSubstitution>(table.Lookups[action.LookupListIndex].Subtables[0]);
            Assert.Equal(new ushort[] { 6, 1281 }, multiple.Sequences[multiple.Coverage.GetIndex(95)]);

            var ligatures = Assert.IsType<LigatureSubstitution>(table.Lookups[18].Subtables[0]);
            var ligature = ligatures.LigatureSets[ligatures.Coverage.GetIndex(1281)][0];
            Assert.Equal(1275, Assert.Single(ligature.ComponentGlyphIds));
            Assert.Equal(1365, ligature.LigatureGlyphId);
        }

        [Fact]
        public void ShouldApplySignedDeltaModulo65536ToRangeCoverage()
        {
            var single = Assert.IsType<SingleSubstitution>(ParseLookup(1, 1, 6, 0xfffe, 2, 1, 0, 2, 0));
            Assert.True(single.TrySubstitute(1, out var glyph));
            Assert.Equal(65535, glyph);
            Assert.Equal(2, single.Coverage.GetIndex(2));
            Assert.Equal(-1, single.Coverage.GetIndex(3));
        }

        [Fact]
        public void ShouldPreserveAlternateOrder()
        {
            var alternate = Assert.IsType<AlternateSubstitution>(ParseLookup(3,
                1, 14, 1, 8, 2, 17, 9, 1, 1, 5));
            Assert.Equal(0, alternate.Coverage.GetIndex(5));
            Assert.Equal(new ushort[] { 17, 9 }, Assert.Single(alternate.AlternateSets));
        }

        [Fact]
        public void ShouldDecodeClassRulesAndNullRuleSets()
        {
            var context = Assert.IsType<ContextSubstitution>(ParseLookup(5,
                2, 26, 32, 2, 0, 12,
                1, 4, 2, 1, 3, 1, 0,
                1, 1, 21,
                1, 21, 2, 1, 3));
            Assert.Empty(context.RuleSets[0]);
            Assert.Equal(0, context.InputClassDef.GetClass(20));
            Assert.Equal(1, context.InputClassDef.GetClass(21));
            Assert.Equal(3, context.InputClassDef.GetClass(22));
            var rule = Assert.Single(context.RuleSets[1]);
            Assert.Equal(3, Assert.Single(rule.InputSequence));
            Assert.Equal(1, Assert.Single(rule.LookupRecords).SequenceIndex);
        }

        [Fact]
        public void ShouldResolveSharedClassDefinitionsInChainedRules()
        {
            var context = Assert.IsType<ContextSubstitution>(ParseLookup(6,
                2, 38, 44, 44, 44, 2, 0, 16,
                1, 4, // One rule for input class 1
                1, 2, 2, 3, 1, 4, 1, 1, 0,
                1, 1, 10, // Coverage
                2, 2, 10, 12, 1, 14, 17, 3));
            Assert.Same(context.InputClassDef, context.BacktrackClassDef);
            Assert.Same(context.InputClassDef, context.LookaheadClassDef);
            Assert.Equal(1, context.InputClassDef.GetClass(12));
            Assert.Equal(0, context.InputClassDef.GetClass(13));
            Assert.Equal(3, context.InputClassDef.GetClass(14));
            var rule = Assert.Single(context.RuleSets[1]);
            Assert.Equal(2, Assert.Single(rule.BacktrackSequence));
            Assert.Equal(3, Assert.Single(rule.InputSequence));
            Assert.Equal(4, Assert.Single(rule.LookaheadSequence));
            Assert.Equal(1, Assert.Single(rule.LookupRecords).SequenceIndex);
        }

        [Fact]
        public void ShouldReadReverseChainedCoverageAndReplacements()
        {
            var reverse = Assert.IsType<ReverseChainingSubstitution>(ParseLookup(8,
                1, 16, 1, 22, 1, 28, 1, 42,
                1, 1, 10, 1, 1, 9, 1, 1, 11));
            Assert.Equal(0, reverse.BacktrackCoverages[0].GetIndex(9));
            Assert.Equal(0, reverse.LookaheadCoverages[0].GetIndex(11));
            Assert.Equal(42, reverse.SubstituteGlyphIds[reverse.Coverage.GetIndex(10)]);
        }

        [Fact]
        public void ShouldReadVersionOnePointOneConditionalFeature()
        {
            var table = Parse(new ushort[]
            {
                1, 1, 14, 16, 28, 0, 30,
                0, // No scripts
                1, 0x6c69, 0x6761, 8, 0, 0, // One liga feature
                0, // No lookups
                1, 0, 0, 1, 0, 16, 0, 30, // Feature variations
                1, 0, 6, 1, 2, 0xe000, 0x4000, // Condition set
                1, 0, 1, 0, 0, 12, 0, 0 // Feature substitution and alternate feature
            });
            var variation = Assert.Single(table.FeatureVariations);
            var condition = Assert.Single(variation.Conditions);
            Assert.Equal(2, condition.AxisIndex);
            Assert.Equal(-0.5f, condition.FilterRangeMinValue);
            Assert.Equal(1f, condition.FilterRangeMaxValue);
            Assert.Equal("liga", Assert.Single(variation.Substitutions).AlternateFeature.FeatureTag);
        }

        [Fact]
        public void ShouldAcceptEmptyHeaderButRejectPartiallyMissingLists()
        {
            var table = Parse(new ushort[] { 1, 0, 0, 0, 0 });
            Assert.Empty(table.Scripts);
            Assert.Empty(table.Features);
            Assert.Empty(table.Lookups);
            Assert.Throws<InvalidDataException>(() => Parse(new ushort[] { 1, 0, 10, 0, 0, 0 }));
        }

        [Fact]
        public void ShouldPreserveIndicesAfterRepeatedCoverageBoundary()
        {
            var single = Assert.IsType<SingleSubstitution>(ParseLookup(1, 1, 6, 1,
                2, 3, 4, 5, 0, 5, 7, 2, 9, 9, 5));
            Assert.Equal(1, single.Coverage.GetIndex(5));
            Assert.Equal(3, single.Coverage.GetIndex(6));
            Assert.Equal(5, single.Coverage.GetIndex(9));
            Assert.Throws<InvalidDataException>(() => ParseLookup(1, 1, 6, 1,
                2, 2, 4, 6, 0, 5, 7, 3));
        }

        [Fact]
        public void ShouldRejectInvalidOffsetsAndRecursiveExtensions()
        {
            Assert.Throws<InvalidDataException>(() => ParseLookup(1, 1, 0xffff, 2));
            Assert.Throws<InvalidDataException>(() => ParseLookup(7, 1, 7, 0, 8, 1));
            Assert.Throws<InvalidDataException>(() => ParseLookup(7, 1, 1, 0xffff, 0xffff));
        }

        private static SubstitutionSubtable ParseLookup(ushort type, params ushort[] subtable)
        {
            ushort[] header =
            {
                1, 0, 10, 12, 14, 0, 0, // Empty script and feature lists
                1, 4, type, 0, 1, 8 // One lookup with one subtable
            };
            return Parse(header.Concat(subtable).ToArray()).Lookups[0].Subtables[0];
        }

        private static GsubTable Parse(ushort[] words)
        {
            using var stream = new MemoryStream();
            stream.Write(new byte[] { 71, 83, 85, 66, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, checked((byte)(words.Length * 2)) });
            foreach (var word in words)
            {
                stream.WriteByte((byte)(word >> 8));
                stream.WriteByte((byte)word);
            }

            stream.Position = 0;
            using var reader = new FontReader(stream);
            return GsubTable.FromReader(reader, TableRecordEntry.FromReader(reader));
        }
    }
}

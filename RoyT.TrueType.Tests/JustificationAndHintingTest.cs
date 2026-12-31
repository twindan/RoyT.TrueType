using RoyT.TrueType.IO;
using RoyT.TrueType.Tables.Gpos;
using RoyT.TrueType.Tables.Vdmx;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class JustificationAndHintingTest
    {
        [Fact]
        public void ShouldReadInstalledArial()
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
            var font = TrueTypeFont.FromFile(path);
            var arabic = font.JstfTable!.Scripts.Single(s => s.ScriptTag == "arab");
            Assert.NotEmpty(arabic.ExtenderGlyphs);
            Assert.All(arabic.ExtenderGlyphs, glyph => Assert.True(glyph < font.MaxpTable!.NumGlyphs));

            var cvt = font.CvtTable!.Values;
            Assert.Equal(font.TableRecordEntries["cvt "].Length, (uint)cvt.Count * 2);
            Assert.Contains(cvt, value => value < 0);
            var program = font.TableRecordEntries["fpgm"];
            var bytes = File.ReadAllBytes(path);
            Assert.Equal(bytes.AsSpan((int)program.Offset, (int)program.Length).ToArray(), font.FpgmTable!.Instructions);

            var group = font.VdmxTable!.GetGroup(96, 96);
            Assert.NotNull(group);
            Assert.Contains(group.Entries, entry => entry.YMin < 0);
        }

        [Fact]
        public void ShouldReadPriorityListsAndEmbeddedMaximumLookups()
        {
            var font = Parse("JSTF", [
                0, 1, 0, 0, 0, 1, 108, 97, 116, 110, 0, 12,
                0, 0, 0, 12, 0, 1, 69, 78, 71, 32, 0, 12,
                0, 1, 0, 4,
                // Both halves use offsets relative to the same priority table.
                0, 20, 0, 0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0, 0, 20, 0, 24,
                0, 1, 0, 7,
                // One embedded GPOS lookup with an X advance for glyph 3.
                0, 1, 0, 4, 0, 1, 0, 0, 0, 1, 0, 8,
                0, 1, 0, 8, 0, 4, 0, 30, 0, 1, 0, 1, 0, 3
            ]);
            var script = Assert.Single(font.JstfTable!.Scripts);
            var language = Assert.Single(script.LanguageSystems);
            Assert.Equal("ENG ", language.LanguageTag);
            var priority = Assert.Single(language.Priorities);
            Assert.Same(priority, Assert.Single(script.DefaultLanguageSystem!.Priorities));
            Assert.Equal(7, Assert.Single(priority.Shrinkage.GsubEnable));
            Assert.Equal(7, Assert.Single(priority.Extension.GposDisable));
            Assert.Empty(priority.Shrinkage.Maximums);
            var lookup = Assert.Single(priority.Extension.Maximums);
            var single = Assert.IsType<SingleAdjustment>(Assert.Single(lookup.Subtables));
            Assert.Equal(0, single.Coverage!.GetIndex(3));
            Assert.Equal(30, Assert.Single(single.Values)!.XAdvance);
        }

        [Fact]
        public void ShouldReadSignedControlValuesAndPreserveProgramBytes()
        {
            Assert.Equal(new short[] { -32768, -1, 1234 },
                Parse("cvt ", [128, 0, 255, 255, 4, 210]).CvtTable!.Values);
            Assert.Equal(new byte[] { 0, 255, 42 }, Parse("fpgm", [0, 255, 42]).FpgmTable!.Instructions);
        }

        [Fact]
        public void ShouldMatchSharedRatioGroupsAndSparseHeights()
        {
            var table = Parse("VDMX", [
                0, 1, 0, 2, 0, 3,
                1, 2, 1, 2, 1, 4, 3, 3, 1, 0, 0, 0,
                0, 24, 0, 24, 0, 40,
                0, 2, 8, 10, 0, 8, 0, 8, 255, 254, 0, 10, 0, 9, 255, 253,
                0, 1, 8, 8, 0, 8, 0, 6, 255, 255
            ]).VdmxTable!;
            Assert.Same(table.Ratios[0].Group, table.Ratios[1].Group);
            var group = table.GetGroup(96, 96)!;
            Assert.Equal(new VdmxRecord(8, 8, -2), group.GetMetrics(8));
            Assert.Null(group.GetMetrics(9));
            Assert.Same(group, table.GetGroup(120, 90));
            Assert.Equal(new VdmxRecord(8, 6, -1), table.GetGroup(72, 144)!.GetMetrics(8));
        }

        [Fact]
        public void ShouldRespectTableBoundaries()
        {
            Assert.Throws<InvalidDataException>(() => Parse("cvt ", [0, 1, 2]));
            Assert.Throws<InvalidDataException>(() => Parse("VDMX",
                [0, 0, 0, 1, 0, 1, 1, 1, 1, 1, 0, 12, 0, 1, 8, 8]));
            Assert.Throws<InvalidDataException>(() => Parse("JSTF",
                [0, 1, 0, 0, 0, 1, 108, 97, 116, 110, 0, 12]));
        }

        private static TrueTypeFont Parse(string tag, byte[] payload)
        {
            var bytes = new byte[28 + payload.Length + 8];
            bytes[1] = 1;
            bytes[5] = 1;
            Encoding.ASCII.GetBytes(tag).CopyTo(bytes, 12);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20), 28);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(24), (uint)payload.Length);
            payload.CopyTo(bytes, 28);
            using var reader = new FontReader(new MemoryStream(bytes));
            return TrueTypeFont.FromStream(reader, "test");
        }
    }
}

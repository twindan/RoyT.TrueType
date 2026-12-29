using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Fvar;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class FvarTableTest
    {
        [Fact]
        public void ShouldReadGoogleSansVariations()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf");
            var table = TrueTypeFont.FromFile(path).FvarTable;

            Assert.Equal(new[] { "opsz", "wght", "GRAD" }, table.Axes.Select(axis => axis.AxisTag));
            var weight = table.Axes[1];
            Assert.Equal(400f, weight.MinValue);
            Assert.Equal(400f, weight.DefaultValue);
            Assert.Equal(700f, weight.MaxValue);
            Assert.Equal(266, weight.AxisNameId);
            Assert.Equal(-50f, table.Axes[2].MinValue);

            Assert.Equal(new[] { 400f, 500f, 700f }, table.Instances.Select(instance => instance.Coordinates[1]));
            Assert.Equal(270, table.Instances[2].SubfamilyNameId);
            Assert.Equal(new[] { 18f, 700f, 0f }, table.Instances[2].Coordinates);
            Assert.All(table.Instances, instance => Assert.Null(instance.PostScriptNameId));
        }

        [Fact]
        public void ShouldRespectRecordOffsetsAndOptionalPostScriptNames()
        {
            using var reader = new FontReader(new MemoryStream(new byte[]
            {
                // Directory entry with table offset 16 and length 60.
                0x66, 0x76, 0x61, 0x72, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, 60,
                // Extended header and axis record.
                0, 1, 0, 1, 0, 18, 0, 2, 0, 1, 0, 22, 0, 2, 0, 10, 0, 0,
                0x47, 0x52, 0x41, 0x44, 0xff, 0xff, 0x80, 0, 0, 0, 0, 0,
                0, 1, 0, 0, 0, 1, 1, 0, 0, 0,
                // Two instances, the second with no PostScript name.
                1, 1, 0, 0, 0, 0, 0x80, 0, 1, 3,
                1, 2, 0, 0, 0, 1, 0, 0, 0xff, 0xff
            }));

            var table = FvarTable.FromReader(reader, TableRecordEntry.FromReader(reader));
            var axis = Assert.Single(table.Axes);
            Assert.True(axis.IsHidden);
            Assert.Equal(-0.5f, axis.MinValue);
            Assert.Equal(0.5f, Assert.Single(table.Instances[0].Coordinates));
            Assert.Equal((ushort)259, table.Instances[0].PostScriptNameId);
            Assert.Null(table.Instances[1].PostScriptNameId);
        }
    }
}

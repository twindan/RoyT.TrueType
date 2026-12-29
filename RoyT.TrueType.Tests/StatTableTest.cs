using RoyT.TrueType.IO;
using RoyT.TrueType.Tables;
using RoyT.TrueType.Tables.Stat;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace RoyT.TrueType.Tests
{
    public class StatTableTest
    {
        [Fact]
        public void ShouldReadGoogleSansStyleAttributes()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GoogleSans-VariableFont_GRAD,opsz,wght.ttf");
            var table = TrueTypeFont.FromFile(path).StatTable;

            Assert.Equal(1, table.MajorVersion);
            Assert.Equal(1, table.MinorVersion);
            Assert.Equal((ushort)2, table.ElidedFallbackNameId);
            Assert.Equal(new[] { "opsz", "wght", "GRAD", "ital" }, table.DesignAxes.Select(axis => axis.AxisTag));
            Assert.Equal(285, table.DesignAxes[3].AxisNameId);
            Assert.Equal(3, table.DesignAxes[3].AxisOrdering);
            Assert.Equal(9, table.AxisValues.Count);

            var opticalSize = table.AxisValues[0];
            Assert.Equal(2, opticalSize.Format);
            Assert.Equal(18f, opticalSize.NominalValue);
            Assert.Equal(18f, opticalSize.RangeMinValue);
            Assert.Equal(float.PositiveInfinity, opticalSize.RangeMaxValue);
            Assert.Equal(6f, table.AxisValues[1].RangeMinValue);
            Assert.Equal(17f, table.AxisValues[1].RangeMaxValue);

            var regular = table.AxisValues[2];
            Assert.Equal(1, regular.Format);
            Assert.Equal((ushort)1, regular.AxisIndex);
            Assert.Equal(278, regular.ValueNameId);
            Assert.True(regular.IsElidableAxisValueName);
            Assert.Equal(400f, regular.Value);
            Assert.Equal(-50f, table.AxisValues[5].Value);

            var italic = table.AxisValues[8];
            Assert.Equal(3, italic.Format);
            Assert.Equal((ushort)3, italic.AxisIndex);
            Assert.Equal(0f, italic.Value);
            Assert.Equal(1f, italic.LinkedValue);
        }

        [Fact]
        public void ShouldReadMultiAxisValuesWithExtendedAxisRecords()
        {
            var table = Parse(new byte[]
            {
                0, 1, 0, 2, 0, 10, 0, 2, 0, 0, 0, 20, 0, 1, 0, 0, 0, 40, 0, 2,
                0x77, 0x67, 0x68, 0x74, 1, 0, 0, 1, 0, 0,
                0x77, 0x64, 0x74, 0x68, 1, 1, 0, 0, 0, 0,
                0, 4, 0, 0, // Offset and padding
                0, 4, 0, 2, 0, 1, 1, 2,
                0, 0, 2, 0xbc, 0, 0,
                0, 1, 0, 62, 0x80, 0
            });

            Assert.Equal("wdth", table.DesignAxes[1].AxisTag);
            var combination = Assert.Single(table.AxisValues);
            Assert.Equal(4, combination.Format);
            Assert.True(combination.IsOlderSiblingFontAttribute);
            Assert.Null(combination.AxisIndex);
            Assert.Equal(700f, combination.AxisValues[0].Value);
            Assert.Equal(1, combination.AxisValues[1].AxisIndex);
            Assert.Equal(62.5f, combination.AxisValues[1].Value);
        }

        [Fact]
        public void ShouldReadVersionOneWithoutFallbackName()
        {
            var table = Parse(new byte[] { 0, 1, 0, 0, 0, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
            Assert.Equal(1, table.MajorVersion);
            Assert.Null(table.ElidedFallbackNameId);
            Assert.Empty(table.DesignAxes);
            Assert.Empty(table.AxisValues);
        }

        [Fact]
        public void ShouldRejectValueOffsetOutsideTable()
        {
            Assert.Throws<InvalidDataException>(() => Parse(new byte[]
            {
                0, 1, 0, 1, 0, 8, 0, 1, 0, 0, 0, 20, 0, 1, 0, 0, 0, 28, 0, 2,
                0x77, 0x67, 0x68, 0x74, 1, 0, 0, 0,
                0, 8
            }));
        }

        private static StatTable Parse(byte[] data)
        {
            byte[] entry = { 0x53, 0x54, 0x41, 0x54, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0, (byte)data.Length };
            using var reader = new FontReader(new MemoryStream(entry.Concat(data).ToArray()));
            return StatTable.FromReader(reader, TableRecordEntry.FromReader(reader));
        }
    }
}

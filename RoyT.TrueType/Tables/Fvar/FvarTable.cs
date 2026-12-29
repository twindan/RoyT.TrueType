using RoyT.TrueType.IO;
using System;
using System.Collections.Generic;
using System.IO;

namespace RoyT.TrueType.Tables.Fvar
{
    /// <summary>
    /// Font Variations Table
    /// </summary>
    public sealed class FvarTable
    {
        public static FvarTable FromReader(FontReader reader, TableRecordEntry entry)
        {
            const int headerSize = 16;
            if (entry.Length < headerSize || (long)entry.Offset + entry.Length > reader.BaseStream.Length)
            {
                throw new InvalidDataException("Invalid fvar table length");
            }

            reader.Seek(entry.Offset);
            var majorVersion = reader.ReadUInt16BigEndian();
            var minorVersion = reader.ReadUInt16BigEndian();
            var axesArrayOffset = reader.ReadUInt16BigEndian();
            reader.ReadUInt16BigEndian(); // Reserved
            var axisCount = reader.ReadUInt16BigEndian();
            var axisSize = reader.ReadUInt16BigEndian();
            var instanceCount = reader.ReadUInt16BigEndian();
            var instanceSize = reader.ReadUInt16BigEndian();

            if (majorVersion != 1 || axisCount == 0)
            {
                return Empty;
            }

            var instancesOffset = axesArrayOffset + (long)axisCount * axisSize;
            var minimumInstanceSize = 4 + 4 * axisCount;
            if (axesArrayOffset < headerSize || axisSize < 20 ||
                (instanceCount > 0 && instanceSize < minimumInstanceSize) ||
                instancesOffset + (long)instanceCount * instanceSize > entry.Length)
            {
                throw new InvalidDataException("Invalid fvar record sizes or offsets");
            }

            List<VariationAxisRecord> axes = new(axisCount);
            for (int i = 0; i < axisCount; i++)
            {
                reader.Seek((long)entry.Offset + axesArrayOffset + (long)i * axisSize);
                axes.Add(VariationAxisRecord.FromReader(reader));
            }

            var hasPostScriptName = instanceSize >= minimumInstanceSize + 2;
            List<InstanceRecord> instances = new(instanceCount);
            for (int i = 0; i < instanceCount; i++)
            {
                reader.Seek(entry.Offset + instancesOffset + (long)i * instanceSize);
                instances.Add(InstanceRecord.FromReader(reader, axisCount, hasPostScriptName));
            }

            return new()
            {
                MajorVersion = majorVersion,
                MinorVersion = minorVersion,
                Axes = axes,
                Instances = instances,
            };
        }

        public static FvarTable Empty { get; } = new()
        {
            Axes = Array.Empty<VariationAxisRecord>(),
            Instances = Array.Empty<InstanceRecord>(),
        };

        public ushort MajorVersion { get; init; }
        public ushort MinorVersion { get; init; }
        public IReadOnlyList<VariationAxisRecord> Axes { get; init; }

        /// <summary>
        /// Named instances explicitly recorded in the font, in file order.
        /// </summary>
        public IReadOnlyList<InstanceRecord> Instances { get; init; }
    }
}

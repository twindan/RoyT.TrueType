using RoyT.TrueType.IO;
using System.Collections.Generic;

namespace RoyT.TrueType.Tables.Fvar
{
    public sealed class InstanceRecord
    {
        public static InstanceRecord FromReader(FontReader reader, int axisCount, bool hasPostScriptName)
        {
            var subfamilyNameId = reader.ReadUInt16BigEndian();
            var flags = (InstanceFlags)reader.ReadUInt16BigEndian();
            var coordinates = new float[axisCount];
            for (int i = 0; i < axisCount; i++)
            {
                coordinates[i] = reader.ReadFixedBigEndian();
            }

            var postScriptNameId = hasPostScriptName ? reader.ReadUInt16BigEndian() : ushort.MaxValue;
            return new()
            {
                SubfamilyNameId = subfamilyNameId,
                Flags = flags,
                Coordinates = coordinates,
                PostScriptNameId = postScriptNameId == ushort.MaxValue ? null : postScriptNameId,
            };
        }

        public ushort SubfamilyNameId { get; init; }
        public InstanceFlags Flags { get; init; }

        /// <summary>
        /// User coordinates in the same order as FvarTable.Axes.
        /// </summary>
        public IReadOnlyList<float> Coordinates { get; init; } = [];
        public ushort? PostScriptNameId { get; init; }
    }
}

using RoyT.TrueType.Tables.Gsub;
using RoyT.TrueType.Tables.Merg;
using System;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        internal MergTable? ReadMerg()
        {
            var version = U16(0);
            if (version != 0)
                throw new NotSupportedException($"Unsupported MERG version {version}");

            var count = U16(2);
            var matrix = U16(4);
            var definitionCount = U16(6);
            var offsets = U16(8);
            if ((count != 0 && matrix < 10) || (definitionCount != 0 && offsets < 10))
                throw new InvalidDataException("Invalid MERG offset");

            Require(offsets, 2L * definitionCount);
            var definitions = new ClassDefinition[definitionCount];
            int previous = -1;
            for (int i = 0; i < definitionCount; i++)
            {
                var definition = ReadClassDef(0, offsets + i * 2, deferOrderCheck: true)
                    ?? throw new InvalidDataException("Missing MERG class definition");
                definitions[i] = definition;

                // MERG requires strictly increasing glyph IDs across all definitions.
                if (definition.ClassValues.Count != 0)
                {
                    if (definition.StartGlyphId <= previous) return null;
                    previous = definition.StartGlyphId + definition.ClassValues.Count - 1;
                    if (previous > ushort.MaxValue) return null;
                }

                foreach (var range in definition.Ranges)
                {
                    if (range.StartGlyphId <= previous || range.StartGlyphId > range.EndGlyphId) return null;
                    previous = range.EndGlyphId;
                }
            }

            return new()
            {
                Version = version,
                MergeClassCount = count,
                ClassDefinitions = definitions,
                MergeEntries = ReadArray(matrix, count, count,
                    row => ReadArray(row, count, 1, p => (MergeFlags)data[p])),
            };
        }
    }
}

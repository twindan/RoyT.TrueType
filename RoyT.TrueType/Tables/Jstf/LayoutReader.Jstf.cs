using RoyT.TrueType.Tables.Jstf;
using RoyT.TrueType.Tables.Gpos;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        internal JstfTable ReadJstf()
        {
            if (U16(0) != 1) throw new NotSupportedException("Unsupported JSTF version");
            return new()
            {
                MajorVersion = 1,
                MinorVersion = U16(2),
                Scripts = ReadArray(6, U16(4), 6, p =>
                {
                    int script = Offset(0, p + 4);
                    return new JstfScript(Tag(p), Optional(script, script, Values) ?? [],
                        Optional(script, script + 2, s => ReadJstfLanguage(null, s)),
                        ReadArray(script + 6, U16(script + 4), 6,
                            q => ReadJstfLanguage(Tag(q), Offset(script, q + 4))));
                }),
            };
        }

        private readonly Dictionary<int, JstfPriority> priorities = new();
        private readonly Dictionary<int, PositioningLookup[]> maximums = new();

        private JstfLanguageSystem ReadJstfLanguage(string? tag, int start)
        {
            return new(tag, ReadArray(start + 2, U16(start), 2, p =>
            {
                int priority = Offset(start, p);
                if (!priorities.TryGetValue(priority, out var result))
                {
                    Require(priority, 20);
                    result = new(ReadAdjustment(priority, priority), ReadAdjustment(priority, priority + 10));
                    priorities.Add(priority, result);
                }

                return result;
            }));
        }

        private JstfAdjustment ReadAdjustment(int priority, int start)
        {
            ushort[] Indices(int field) => Optional(priority, field, Values) ?? [];
            return new(Indices(start), Indices(start + 2), Indices(start + 4), Indices(start + 6),
                Optional(priority, start + 8, ReadMaximums) ?? []);
        }

        private PositioningLookup[] ReadMaximums(int start)
        {
            if (maximums.TryGetValue(start, out var cached)) return cached;
            var lookups = ReadPositioningLookups(start);
            foreach (var lookup in lookups)
            {
                if (lookup.LookupType is 7 or 8 || lookup.Subtables.Any(t =>
                    t is ExtensionPositioning { ExtensionLookupType: 7 or 8 }))
                    throw new InvalidDataException("Contextual positioning is not allowed in JSTF maximums");
            }

            return maximums[start] = lookups;
        }
    }
}

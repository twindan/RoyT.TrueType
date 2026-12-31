using RoyT.TrueType.Tables.Gsub;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RoyT.TrueType.Tables.Layout
{
    // All positions are local to the layout buffer. Each offset is resolved against its owning table.
    internal sealed partial class LayoutReader
    {
        private readonly byte[] data;
        private readonly Dictionary<int, CoverageTable> coverages = new();
        private readonly Dictionary<int, ClassDefinition> classes = new();
        private readonly Dictionary<int, ushort[]> sequences = new();
        private readonly Dictionary<(ushort Type, int Offset), SubstitutionSubtable> subtables = new();
        private int lookupCount;
        private int featureCount;

        internal LayoutReader(byte[] data)
        {
            this.data = data;
        }

        private void Require(int position, long size)
        {
            if (position < 0 || size < 0 || position + size > data.Length)
            {
                throw new InvalidDataException("Invalid layout offset or length");
            }
        }

        private ushort U16(int position)
        {
            Require(position, 2);
            return (ushort)((data[position] << 8) | data[position + 1]);
        }

        private int U32(int position)
        {
            uint value = ((uint)U16(position) << 16) | U16(position + 2);
            if (value > int.MaxValue)
            {
                throw new InvalidDataException("layout offset or count exceeds table size");
            }

            return (int)value;
        }

        private int Offset(int origin, int field, bool wide = false)
        {
            int relative = wide ? U32(field) : U16(field);
            if (relative == 0 || relative >= data.Length - origin)
            {
                throw new InvalidDataException("Invalid layout subtable offset");
            }

            return origin + relative;
        }

        private T[] ReadArray<T>(int position, int count, int stride, Func<int, T> read)
        {
            Require(position, (long)count * stride);
            var result = new T[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = read(position + i * stride);
            }

            return result;
        }

        private ushort[] Values(int position)
        {
            if (!sequences.TryGetValue(position, out var values))
            {
                values = ReadArray(position + 2, U16(position), 2, U16);
                sequences.Add(position, values);
            }

            return values;
        }

        private string Tag(int position) => Encoding.ASCII.GetString(data, position, 4);

        internal GsubTable ReadGsub()
        {
            if (U16(0) != 1)
            {
                return GsubTable.Empty;
            }

            var minor = U16(2);
            // Some fonts emit just a version 1.0 header with three null lists.
            if (minor == 0 && data.Length == 10 && U16(4) == 0 && U16(6) == 0 && U16(8) == 0)
            {
                return new GsubTable { MajorVersion = 1 };
            }

            var lists = ReadLists(minor);
            return new()
            {
                MajorVersion = 1,
                MinorVersion = minor,
                Scripts = lists.Scripts,
                Features = lists.Features,
                Lookups = ReadArray(lists.Lookups + 2, lookupCount, 2, p => ReadLookup(Offset(lists.Lookups, p))),
                FeatureVariations = lists.Variations,
            };
        }

        private (ScriptRecord[] Scripts, FeatureRecord[] Features, int Lookups, FeatureVariationRecord[] Variations) ReadLists(ushort minor)
        {
            int scripts = Offset(0, 4);
            int features = Offset(0, 6);
            int lookups = Offset(0, 8);
            featureCount = U16(features);
            lookupCount = U16(lookups);
            var records = ReadArray(features + 2, featureCount, 6, p => ReadFeature(Tag(p), Offset(features, p + 4)));
            var scriptRecords = ReadArray(scripts + 2, U16(scripts), 6, p => ReadScript(Tag(p), Offset(scripts, p + 4)));
            var variations = minor >= 1 && U32(10) != 0
                ? ReadVariations(Offset(0, 10, true), records) : Array.Empty<FeatureVariationRecord>();
            return (scriptRecords, records, lookups, variations);
        }

        private ScriptRecord ReadScript(string tag, int start) => new()
        {
            ScriptTag = tag,
            DefaultLanguageSystem = U16(start) == 0 ? null : ReadLanguage(null, Offset(start, start)),
            LanguageSystems = ReadArray(start + 4, U16(start + 2), 6, p => ReadLanguage(Tag(p), Offset(start, p + 4))),
        };

        private LanguageSystem ReadLanguage(string? tag, int start)
        {
            var required = U16(start + 2);
            var indices = Values(start + 4);
            if ((required != ushort.MaxValue && required >= featureCount) || Array.Exists(indices, i => i >= featureCount))
            {
                throw new InvalidDataException("Invalid layout feature index");
            }

            return new()
            {
                LanguageTag = tag,
                RequiredFeatureIndex = required == ushort.MaxValue ? null : required,
                FeatureIndices = indices,
            };
        }

        private FeatureRecord ReadFeature(string tag, int start)
        {
            var indices = Values(start + 2);
            if (Array.Exists(indices, i => i >= lookupCount))
            {
                throw new InvalidDataException("Invalid layout lookup index");
            }

            return new() { FeatureTag = tag, FeatureParamsOffset = U16(start), LookupListIndices = indices };
        }

        private LookupTable ReadLookup(int start)
        {
            var type = U16(start);
            var flags = U16(start + 2);
            var count = U16(start + 4);
            return new()
            {
                LookupType = type,
                LookupFlag = flags,
                MarkFilteringSet = (flags & 0x10) != 0 ? U16(start + 6 + count * 2) : null,
                Subtables = ReadArray(start + 6, count, 2, p => ReadSubtable(type, Offset(start, p))),
            };
        }

        private FeatureVariationRecord[] ReadVariations(int start, FeatureRecord[] features)
        {
            if (U16(start) != 1)
            {
                return Array.Empty<FeatureVariationRecord>();
            }

            return ReadArray(start + 8, U32(start + 4), 8, p => new FeatureVariationRecord
            {
                Conditions = U32(p) == 0 ? Array.Empty<Condition>() : ReadConditions(Offset(start, p, true)),
                Substitutions = U32(p + 4) == 0 ? Array.Empty<FeatureSubstitution>()
                    : ReadFeatureSubstitutions(Offset(start, p + 4, true), features),
            });
        }

        private Condition[] ReadConditions(int start)
        {
            return ReadArray(start + 2, U16(start), 4, p =>
            {
                int condition = Offset(start, p, true);
                var format = U16(condition);
                if (format != 1)
                {
                    return new Condition { Format = format };
                }

                return new Condition
                {
                    Format = format,
                    AxisIndex = U16(condition + 2),
                    FilterRangeMinValue = unchecked((short)U16(condition + 4)) / 16384f,
                    FilterRangeMaxValue = unchecked((short)U16(condition + 6)) / 16384f,
                };
            });
        }

        private FeatureSubstitution[] ReadFeatureSubstitutions(int start, FeatureRecord[] features)
        {
            if (U16(start) != 1)
            {
                return Array.Empty<FeatureSubstitution>();
            }

            return ReadArray(start + 6, U16(start + 4), 6, p =>
            {
                var index = U16(p);
                if (index >= features.Length)
                {
                    throw new InvalidDataException("Invalid layout alternate feature index");
                }

                return new FeatureSubstitution
                {
                    FeatureIndex = index,
                    AlternateFeature = ReadFeature(features[index].FeatureTag, Offset(start, p + 2, true)),
                };
            });
        }
    }
}

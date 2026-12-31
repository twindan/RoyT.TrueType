using RoyT.TrueType.Tables.Gsub;
using System;
using System.IO;

namespace RoyT.TrueType.Tables.Layout
{
    internal sealed partial class LayoutReader
    {
        private ContextSubstitution ReadContext(int start, ushort format, bool chained)
        {
            if (format == 3)
            {
                return ReadCoverageContext(start, chained);
            }

            int position = start + 4;
            ClassDefinition? backtrack = null;
            ClassDefinition? input = null;
            ClassDefinition? lookahead = null;
            if (format == 2)
            {
                if (chained)
                {
                    backtrack = ReadClassDef(start, position);
                    input = ReadClassDef(start, position + 2);
                    lookahead = ReadClassDef(start, position + 4);
                    position += 6;
                }
                else
                {
                    input = ReadClassDef(start, position);
                    position += 2;
                }
            }

            return new()
            {
                Format = format,
                Coverage = ReadCoverage(start, start + 2),
                BacktrackClassDef = backtrack,
                InputClassDef = input,
                LookaheadClassDef = lookahead,
                RuleSets = ReadArray(position + 2, U16(position), 2, p =>
                {
                    if (U16(p) == 0)
                    {
                        return Array.Empty<ContextRule>();
                    }

                    int set = Offset(start, p);
                    return ReadArray(set + 2, U16(set), 2, q => ReadRule(Offset(set, q), chained));
                }),
            };
        }

        private ContextRule ReadRule(int position, bool chained)
        {
            var backtrack = chained ? Values(position) : Array.Empty<ushort>();
            if (chained)
            {
                position += 2 + 2 * backtrack.Length;
            }

            int inputCount = U16(position);
            // Non-chained rules put the lookup count before the remaining input glyphs.
            int countPosition = position + 2;
            position += chained ? 2 : 4;
            var input = ReadArray(position, inputCount - 1, 2, U16);
            position += 2 * input.Length;
            var lookahead = chained ? Values(position) : Array.Empty<ushort>();
            if (chained)
            {
                countPosition = position + 2 + 2 * lookahead.Length;
                position = countPosition + 2;
            }

            return new()
            {
                BacktrackSequence = backtrack,
                InputSequence = input,
                LookaheadSequence = lookahead,
                LookupRecords = ReadLookupRecords(position, U16(countPosition), inputCount),
            };
        }

        private ContextSubstitution ReadCoverageContext(int start, bool chained)
        {
            int position = start + 2;
            var backtrack = chained ? ReadCoverages(start, ref position) : Array.Empty<CoverageTable>();
            int inputCount = U16(position);
            if (inputCount == 0)
            {
                throw new InvalidDataException("Empty layout input sequence");
            }

            int countPosition = position + 2;
            position += chained ? 2 : 4;
            var input = ReadArray(position, inputCount, 2, p => ReadCoverage(start, p));
            position += inputCount * 2;
            var lookahead = chained ? ReadCoverages(start, ref position) : Array.Empty<CoverageTable>();
            if (chained)
            {
                countPosition = position;
                position += 2;
            }

            return new()
            {
                Format = 3,
                Coverage = input[0],
                BacktrackCoverages = backtrack,
                InputCoverages = input,
                LookaheadCoverages = lookahead,
                LookupRecords = ReadLookupRecords(position, U16(countPosition), inputCount),
            };
        }

        private CoverageTable[] ReadCoverages(int start, ref int position)
        {
            var result = ReadArray(position + 2, U16(position), 2, p => ReadCoverage(start, p));
            position += 2 + result.Length * 2;
            return result;
        }

        private SequenceLookup[] ReadLookupRecords(int position, int count, int inputCount)
        {
            return ReadArray(position, count, 4, p =>
            {
                var sequence = U16(p);
                var lookup = U16(p + 2);
                if (sequence >= inputCount || lookup >= lookupCount)
                {
                    throw new InvalidDataException("Invalid layout sequence lookup record");
                }

                return new SequenceLookup { SequenceIndex = sequence, LookupListIndex = lookup };
            });
        }
    }
}

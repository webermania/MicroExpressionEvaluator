using System;
using System.Collections.Generic;
using System.Linq;
using MicroExpressionEvaluator.Tests.Earlier;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     The current version against version 1.0.4 (Earlier/MicroEx104.cs), on random sequences of the pieces
    ///     an expression is made of. Most sequences are no valid expression, which is what is wanted here:
    ///     the same result or the same error, with the same message, is expected for all of them, except
    ///     where a change was intended. There are two such exceptions, and the test counts both:
    ///     1. version 1.0.4 called itself until the stack ended (this copy of it throws instead);
    ///     2. the sequence has a bracket or an operator somewhere between its first and its last quote.
    ///        That is wider than "inside a text": it also covers a sequence whose two texts stand on both
    ///        sides of an operator. For these the kind of change is counted, and where C# knows a result,
    ///        the compiler is the judge.
    /// </summary>
    [TestClass]
    public class EarlierVersionTests
    {
        private static readonly string[] Pieces =
        {
            "true", "false", "TRUE", "1", "2", "-1", "0.5", "1,5", "007", "x",
            "\"a\"", "\"b\"", "\"\"", "\"a b\"", "\"", "(", ")", "(", ")", "!", "!",
            "||", "&&", "==", "!=", "<", ">", "<=", ">=", "|", "&", "=", " ", " ",
        };

        [TestMethod]
        public void RandomSequencesGiveTheSameOutcomeAsVersion104()
        {
            RandomNumbers random = new RandomNumbers(20261226);
            int same = 0, endedTheProcess = 0;
            List<string> different = new List<string>();
            List<string[]> quotedText = new List<string[]>();

            Library.WithCulture("", () =>
            {
                for (int i = 0; i < 200000; i++)
                {
                    string sequence = string.Concat(Enumerable.Range(0, 1 + random.Next(12)).Select(_ => Pieces[random.Next(Pieces.Length)]));

                    string now = Library.Outcome(sequence);
                    string earlier = Library.Outcome(sequence, MicroEx104.Evaluate);

                    if (now == earlier)
                    {
                        same++;
                    }
                    else if (earlier == "throws EndlessRecursionException: " + new EndlessRecursionException().Message)
                    {
                        // intended change 1: such input now has an outcome like any other (LongInputTests)
                        endedTheProcess++;
                    }
                    else if (HasBracketOrOperatorBetweenQuotes(sequence))
                    {
                        // intended change 2: brackets and operators inside quoted text are text (QuotedTextTests)
                        quotedText.Add(new[] { sequence, earlier, now });
                    }
                    else if (different.Count < 10)
                    {
                        different.Add($"{sequence}\n    1.0.4: {earlier}\n    now:   {now}");
                    }
                }
            });

            Assert.IsEmpty(different, "\n" + string.Join("\n", different));

            // Where quoted text is read differently, the C# compiler is the judge: no sequence may have had
            // the compiler's result in 1.0.4 and have another outcome now.
            string[] compiler = CSharpCompiler.Ask(quotedText.Select(q => q[0]).ToList());
            int nowAsTheCompiler = 0, noLongerAsTheCompiler = 0;
            int refusedBothWays = 0, refusedThenResult = 0, resultThenRefused = 0, otherResult = 0;
            for (int i = 0; i < quotedText.Count; i++)
            {
                bool compilerHasResult = compiler[i] == "True" || compiler[i] == "False";
                nowAsTheCompiler += compilerHasResult && quotedText[i][2] == compiler[i] ? 1 : 0;
                noLongerAsTheCompiler += compilerHasResult && quotedText[i][1] == compiler[i] ? 1 : 0;

                bool refusedEarlier = quotedText[i][1].StartsWith("throws "), refusedNow = quotedText[i][2].StartsWith("throws ");
                refusedBothWays += refusedEarlier && refusedNow ? 1 : 0;
                refusedThenResult += refusedEarlier && !refusedNow ? 1 : 0;
                resultThenRefused += !refusedEarlier && refusedNow ? 1 : 0;
                otherResult += !refusedEarlier && !refusedNow ? 1 : 0;
            }

            Assert.AreEqual(
                "refused with another message 5190, refused in 1.0.4 and a result now 30, a result in 1.0.4 and refused now 9, another result 0",
                $"refused with another message {refusedBothWays}, refused in 1.0.4 and a result now {refusedThenResult}, " +
                $"a result in 1.0.4 and refused now {resultThenRefused}, another result {otherResult}");

            Assert.AreEqual(
                "same outcome 194493, ended the process in 1.0.4: 278, quoted text read differently 5229, " +
                "of these now as the compiler says 2, no longer as the compiler says 0",
                $"same outcome {same}, ended the process in 1.0.4: {endedTheProcess}, quoted text read differently {quotedText.Count}, " +
                $"of these now as the compiler says {nowAsTheCompiler}, no longer as the compiler says {noLongerAsTheCompiler}");
        }

        private static bool HasBracketOrOperatorBetweenQuotes(string sequence)
        {
            int first = sequence.IndexOf('"');
            int last = sequence.LastIndexOf('"');
            return first != last && sequence.Substring(first, last - first).IndexOfAny("()|&!=<>".ToCharArray()) != -1;
        }

        /// <summary>SplitMix64: the same numbers on every runtime.</summary>
        private sealed class RandomNumbers
        {
            private ulong state;

            public RandomNumbers(ulong seed)
            {
                state = seed;
            }

            public int Next(int below)
            {
                unchecked
                {
                    state += 0x9E3779B97F4A7C15UL;
                    ulong z = state;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return (int)((z ^ (z >> 31)) % (ulong)below);
                }
            }
        }
    }
}

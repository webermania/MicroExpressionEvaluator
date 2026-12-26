using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     The library against the C# compiler. A result is true or false; anything else (an error, a value
    ///     that is no bool) is no result. The counts are fixed here so that they cannot drift unnoticed;
    ///     TESTING.md explains each group of differences.
    /// </summary>
    [TestClass]
    public class CompilerComparisonTests
    {
        [TestMethod]
        [DataRow("edge-cases.tsv")]
        [DataRow("demo.tsv")]
        public void RecordedCompilerAnswersAreWhatTheCompilerSays(string file)
        {
            List<Case> cases = CaseFile.Read(file);
            string[] answers = CSharpCompiler.Ask(cases.Select(c => c.Expression).ToList());

            List<string> different = new List<string>();
            // A "..."u8 literal is a ReadOnlySpan<byte>. .NET Framework has no such type, so there the compiler
            // rejects the one case that uses it, for a reason that has nothing to do with the expression.
            bool runtimeHasSpan = typeof(object).Assembly.GetType("System.ReadOnlySpan`1") != null;

            for (int i = 0; i < cases.Count; i++)
            {
                if (!runtimeHasSpan && cases[i].Expression != null && cases[i].Expression.Contains("\"u8"))
                {
                    continue;
                }

                if (answers[i] != cases[i].Compiler)
                {
                    different.Add($"{cases[i].Id} {cases[i].Expression}\n    recorded: {cases[i].Compiler}\n    now:      {answers[i]}");
                }
            }

            Assert.IsEmpty(different, "\n" + string.Join("\n", different.Take(10)));
        }

        [TestMethod]
        public void EdgeCases_HowOftenLibraryAndCompilerAgree()
        {
            Tally tally = new Tally();
            foreach (Case c in CaseFile.Read("edge-cases.tsv"))
            {
                tally.Add(c.Compiler, c.Library);
            }

            Assert.AreEqual(
                "same result 1929, no result from either 1517, only the compiler has a result 124, only the library has a result 182, different result 18, compiler not asked 10",
                tally.ToString());
        }

        [TestMethod]
        public void RandomExpressions_NoDifferentResult()
        {
            List<string> expressions = new RandomExpressions(seed: 20261225).Generate(perKind: 8000);
            Assert.HasCount(24000, expressions);

            string[] compiler = CSharpCompiler.Ask(expressions);
            Tally tally = new Tally();
            Library.WithCulture("", () =>
            {
                for (int i = 0; i < expressions.Count; i++)
                {
                    tally.Add(compiler[i], Library.Outcome(expressions[i]), expressions[i]);
                }
            });

            Assert.AreEqual(0, tally.DifferentResult, "\n" + string.Join("\n", tally.Examples));
            Assert.AreEqual(
                "same result 11480, no result from either 7883, only the compiler has a result 4041, only the library has a result 596, different result 0, compiler not asked 0",
                tally.ToString());
        }

        // The same with text that holds brackets and operators, which the first run does not have.
        [TestMethod]
        public void RandomExpressions_TextWithBracketsAndOperators_NoDifferentResult()
        {
            List<string> expressions = new RandomExpressions(seed: 20261226, textWithStructure: true).Generate(perKind: 4000);
            Assert.HasCount(12000, expressions);

            string[] compiler = CSharpCompiler.Ask(expressions);
            Tally tally = new Tally();
            Library.WithCulture("", () =>
            {
                for (int i = 0; i < expressions.Count; i++)
                {
                    tally.Add(compiler[i], Library.Outcome(expressions[i]), expressions[i]);
                }
            });

            Assert.AreEqual(0, tally.DifferentResult, "\n" + string.Join("\n", tally.Examples));
            Assert.AreEqual("same result 5872, no result from either 3929, only the compiler has a result 1948, only the library has a result 251, different result 0, compiler not asked 0", tally.ToString());
        }

        /// <summary>Counts in how many cases library and compiler say the same.</summary>
        private sealed class Tally
        {
            public int SameResult, NoResultFromEither, OnlyCompilerHasResult, OnlyLibraryHasResult, DifferentResult, NotAsked;
            public List<string> Examples = new List<string>();

            public void Add(string compiler, string library, string expression = null)
            {
                bool compilerAnswers = compiler == "True" || compiler == "False";
                bool libraryAnswers = library == "True" || library == "False";

                if (compiler == CSharpCompiler.CannotBeAsked)
                {
                    NotAsked++;
                }
                else if (compilerAnswers && libraryAnswers && compiler == library)
                {
                    SameResult++;
                }
                else if (compilerAnswers && libraryAnswers)
                {
                    DifferentResult++;
                    if (Examples.Count < 10)
                    {
                        Examples.Add($"{expression}\n    compiler: {compiler}\n    library:  {library}");
                    }
                }
                else if (compilerAnswers)
                {
                    OnlyCompilerHasResult++;
                }
                else if (libraryAnswers)
                {
                    OnlyLibraryHasResult++;
                }
                else
                {
                    NoResultFromEither++;
                }
            }

            public override string ToString()
            {
                return $"same result {SameResult}, no result from either {NoResultFromEither}, only the compiler has a result {OnlyCompilerHasResult}, " +
                       $"only the library has a result {OnlyLibraryHasResult}, different result {DifferentResult}, compiler not asked {NotAsked}";
            }
        }
    }
}

using System.Collections.Generic;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     Data/edge-cases.tsv holds 3780 expressions with the outcome of each: operator order, every operator
    ///     with every pair of types, number forms, strings, brackets and faulty input. Data/demo.tsv holds the
    ///     expressions of the TestAndDemo program. An outcome is a result or the exact error.
    /// </summary>
    [TestClass]
    public class EdgeCaseTests
    {
        [TestMethod]
        [DataRow("edge-cases.tsv", 3780)]
        [DataRow("demo.tsv", 84)]
        public void EveryCaseHasItsRecordedOutcome_InvariantCulture(string file, int count)
        {
            Check(file, count, "", german: false);
        }

        [TestMethod]
        [DataRow("edge-cases.tsv", 3780)]
        [DataRow("demo.tsv", 84)]
        public void EveryCaseHasItsRecordedOutcome_EnglishCulture(string file, int count)
        {
            if (!Library.HasCultureData())
            {
                Assert.Inconclusive("This runtime has no culture data (invariant globalization).");
            }

            Check(file, count, "en-US", german: false);
        }

        [TestMethod]
        [DataRow("edge-cases.tsv", 3780)]
        [DataRow("demo.tsv", 84)]
        public void EveryCaseHasItsRecordedOutcome_GermanCulture(string file, int count)
        {
            if (!Library.HasCultureData())
            {
                Assert.Inconclusive("This runtime has no culture data (invariant globalization).");
            }

            Check(file, count, "de-DE", german: true);
        }

        private static void Check(string file, int count, string culture, bool german)
        {
            List<Case> cases = CaseFile.Read(file);
            Assert.HasCount(count, cases, "number of cases in " + file);

            List<string> different = new List<string>();
            Library.WithCulture(culture, () =>
            {
                foreach (Case c in cases)
                {
                    string expected = german ? c.LibraryGerman : c.Library;
                    string actual = Library.Outcome(c.Expression);
                    if (actual != expected)
                    {
                        different.Add($"{c.Id} {c.Expression}\n    recorded: {expected}\n    now:      {actual}");
                    }
                }
            });

            Assert.IsEmpty(different, "\n" + string.Join("\n", different.GetRange(0, System.Math.Min(10, different.Count))));
        }
    }
}

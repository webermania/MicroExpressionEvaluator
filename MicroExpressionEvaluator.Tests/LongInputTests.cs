using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     No input ends the process. Up to version 1.0.4 a long or faulty expression could: the evaluator
    ///     called itself once per term, group or operator until the stack was used up, which no caller can
    ///     catch. Every test here runs on a thread with a small stack (256 KiB, the size IIS gives a 32-bit
    ///     worker thread), where version 1.0.4 ended between 216 and 896 elements.
    /// </summary>
    [TestClass]
    public class LongInputTests
    {
        private const int SmallStack = 256 * 1024;
        private const int Many = 20000;

        [TestMethod]
        public void ManyTermsJoinedByAnd()
        {
            Assert.AreEqual("True", OnSmallStack(Repeat("true", " && ", Many)));
            Assert.AreEqual("False", OnSmallStack(Repeat("true", " && ", Many) + " && false"));
        }

        [TestMethod]
        public void ManyTermsJoinedByOr()
        {
            Assert.AreEqual("False", OnSmallStack(Repeat("false", " || ", Many)));
            Assert.AreEqual("True", OnSmallStack(Repeat("false", " || ", Many) + " || true"));
        }

        [TestMethod]
        public void AListOfManyIds()
        {
            string ids = string.Join(" || ", Enumerable.Range(1, Many).Select(id => "20000 == " + id));

            Assert.AreEqual("True", OnSmallStack(ids));
            Assert.AreEqual("False", OnSmallStack(ids.Replace("20000 == 20000", "20000 == 0")));
        }

        [TestMethod]
        public void ManyNestedBrackets()
        {
            Assert.AreEqual("True", OnSmallStack(new string('(', Many) + "true" + new string(')', Many)));
        }

        [TestMethod]
        public void ManyGroups()
        {
            // every group is different, so that none is solved together with another one
            string groups = string.Join(" && ", Enumerable.Range(0, Many / 4).Select(i => "(" + i + " < " + (i + 1) + ")"));

            Assert.AreEqual("True", OnSmallStack(groups));
            Assert.AreEqual("False", OnSmallStack(groups + " && (2 < 1)"));
        }

        [TestMethod]
        public void ALongChainOfEqualities()
        {
            // For bools every grouping of == and != gives the same result, so the expected value is simply
            // folded from the left here.
            StringBuilder chain = new StringBuilder("true");
            bool expected = true;
            for (int i = 1; i < Many / 4; i++)
            {
                bool value = i % 3 == 0;
                bool equal = i % 2 == 0;
                chain.Append(equal ? " == " : " != ").Append(value ? "true" : "false");
                expected = equal ? expected == value : expected != value;
            }

            Assert.AreEqual(expected ? "True" : "False", OnSmallStack(chain.ToString()));
        }

        [TestMethod]
        public void ManyNegations()
        {
            Assert.AreEqual("True", OnSmallStack(new string('!', Many) + "true"));
            Assert.AreEqual("False", OnSmallStack(new string('!', Many + 1) + "true"));
        }

        [TestMethod]
        public void InputsThatEndedTheProcessInVersion104()
        {
            string[] inputs = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Data", "ended-the-process-in-1.0.4.txt"), Encoding.UTF8)
                .Where(line => line.Length > 0 && line[0] != '#').ToArray();
            Assert.HasCount(27, inputs);

            int results = 0, errors = 0;
            foreach (string input in inputs)
            {
                string outcome = OnSmallStack(input);

                // a result, or an error the caller can catch; reaching this line at all is the test
                Assert.IsTrue(outcome == "True" || outcome == "False" || outcome.StartsWith("throws "), input + " => " + outcome);
                results += outcome.StartsWith("throws ") ? 0 : 1;
                errors += outcome.StartsWith("throws ") ? 1 : 0;
            }

            Assert.AreEqual("7 give a result, 20 are refused", $"{results} give a result, {errors} are refused");
        }

        private static string Repeat(string term, string separator, int count)
        {
            return string.Join(separator, Enumerable.Repeat(term, count));
        }

        private static string OnSmallStack(string expression)
        {
            string outcome = null;
            Thread thread = new Thread(() => outcome = Library.Outcome(expression), SmallStack);
            thread.Start();
            thread.Join();
            return outcome;
        }
    }
}

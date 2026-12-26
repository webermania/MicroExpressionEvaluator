using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MicroExpressionEvaluator.Tests
{
    [TestClass]
    public class ThreadTests
    {
        /// <summary>
        ///     Evaluate keeps nothing between calls, so many threads may call it at once.
        ///     (MicroEx.StringComparison is the exception: it is one setting for the process.)
        /// </summary>
        [TestMethod]
        public void SixteenThreadsGetTheSameOutcomesAsOne()
        {
            List<Case> cases = CaseFile.Read("edge-cases.tsv");
            int wrong = 0;

            Thread[] threads = Enumerable.Range(0, 16).Select(number => new Thread(() =>
            {
                Library.WithCulture("", () =>
                {
                    for (int round = 0; round < 5; round++)
                    {
                        // every thread starts at another place, so that different expressions meet
                        for (int i = 0; i < cases.Count; i++)
                        {
                            Case c = cases[(i + number * 229) % cases.Count];
                            if (Library.Outcome(c.Expression) != c.Library)
                            {
                                Interlocked.Increment(ref wrong);
                            }
                        }
                    }
                });
            })).ToArray();

            foreach (Thread thread in threads)
            {
                thread.Start();
            }

            foreach (Thread thread in threads)
            {
                thread.Join();
            }

            Assert.AreEqual(0, wrong);
        }
    }
}

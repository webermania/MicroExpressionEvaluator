using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     Quoted text begins at a " that starts a value and ends at the next " that is followed by an
    ///     operator, a ) or the end of the expression. What is in between is text.
    /// </summary>
    [TestClass]
    public class QuotedTextTests
    {
        [TestMethod]
        [DataRow("\"Smith (Jr.)\" == \"Smith (Jr.)\"", true)]
        [DataRow("\"a(b\" == \"a(b\"", true)]
        [DataRow("\":-)\" != \":-(\"", true)]
        [DataRow("\"x || y\" == \"x || y\"", true)]
        [DataRow("\"R&D && sales\" == \"R&D && sales\"", true)]
        [DataRow("\"a == b\" != \"a != b\"", true)]
        [DataRow("\"<html>\" == \"<html>\"", true)]
        [DataRow("\"1 < 2\" == \"1 < 2\"", true)]
        [DataRow("\"!important\" == \"!important\"", true)]
        [DataRow("\"(true)\" == \"true\"", false)]
        [DataRow("\"status (true)\" == \"status true\"", false)]
        [DataRow("(\"a) (b\" == \"a) (b\") && !(\"x\" == \"(x)\")", true)]
        [DataRow("\"open\" == \"open\" || \"a) (b\" == \"c\"", true)]
        public void BracketsAndOperatorsInsideQuotesAreText(string expression, bool expected)
        {
            Assert.AreEqual(expected, MicroEx.Evaluate(expression));
        }

        [TestMethod]
        [DataRow("\"5\" wide\" == \"5\" wide\"", true)]
        [DataRow("\"say \"hi\" (twice)\" == \"say \"hi\" (twice)\"", true)]
        [DataRow("\"a\"b\" == \"a\"c\"", false)]
        public void AQuoteInsideTextStaysTextUnlessAnOperatorFollowsIt(string expression, bool expected)
        {
            Assert.AreEqual(expected, MicroEx.Evaluate(expression));
        }

        // The price of that rule, recorded here: a stray word after a text joins it with the next text.
        // The first expression is read as the text  a" x || "b  compared with  b.  Version 1.0.4 refused
        // all three, because it cut at every operator, also inside text.
        [TestMethod]
        [DataRow("\"a\" x || \"b\" == \"b\"", "False")]
        [DataRow("\"a\" x || \"b\" != \"c\"", "True")]
        [DataRow("\"abc\".Length > 2 || \"a\" == \"b\"", "False")]
        [DataRow("\"a\" x", "throws ArgumentException: String '\"a\" x' was not recognized as a valid Boolean.")]
        [DataRow("\"a\" == \"a\" x", "throws Exception: Invalid input i1:'\"a\"' i2:'\"a\"'! Operator cannot be applied to operands of type 'string' and 'unknown object'.")]
        public void AStrayWordAfterATextCanJoinTwoTexts(string expression, string outcome)
        {
            Assert.AreEqual(outcome, Library.Outcome(expression));
        }

        // Whether a value is text is decided character by character. Up to version 1.0.4 it was decided by
        // the rules of the thread's language, which do not see a quote in front of an accent that stands
        // alone (U+0301): such text was refused.
        [TestMethod]
        [DataRow("\"\u0301a\" == \"\u0301a\"", "True")]
        [DataRow("\"\u0301a\" != \"\u0301a\"", "False")]
        [DataRow("\"\u0301a\" == \"DE\"", "False")]
        [DataRow("\"a\" == \"\u0308b\"", "False")]
        [DataRow("\"a\u0301\" == \"a\u0301\"", "True")]
        [DataRow("true && \"\u0301\" == \"\u0301\"", "True")]
        [DataRow("\"e\u0301\" == \"\u00e9\"", "False")]
        public void TextThatBeginsOrEndsWithACombiningCharacterIsText(string expression, string outcome)
        {
            foreach (string culture in Library.HasCultureData() ? new[] { "", "en-US", "de-DE", "th-TH" } : new[] { "" })
            {
                Library.WithCulture(culture, () => Assert.AreEqual(outcome, Library.Outcome(expression), "culture '" + culture + "'"));
            }
        }

        // Characters that a comparison by language rules skips (zero width space, soft hyphen, byte order
        // mark) are characters like any other here: they are no value, on every runtime.
        [TestMethod]
        [DataRow("(\u200b)", "throws ArgumentException: String '\u200b' was not recognized as a valid Boolean.")]
        [DataRow("(\ufeff)", "throws ArgumentException: String '\ufeff' was not recognized as a valid Boolean.")]
        [DataRow("true && (\u00ad)", "throws ArgumentException: String '\u00ad' was not recognized as a valid Boolean.")]
        [DataRow("\"a\"\u00ad == \"a\"", "throws ArgumentException: String '\"a\"\u00ad == \"a\"' was not recognized as a valid Boolean.")]
        public void InvisibleCharactersAreNotSkipped(string expression, string outcome)
        {
            foreach (string culture in Library.HasCultureData() ? new[] { "", "en-US", "de-DE" } : new[] { "" })
            {
                Library.WithCulture(culture, () => Assert.AreEqual(outcome, Library.Outcome(expression), "culture '" + culture + "'"));
            }
        }

        // There is no escape for a quote. Text that holds a quote followed by an operator ends at that quote,
        // which is why values from outside must not be pasted into an expression unchecked.
        [TestMethod]
        public void AQuoteFollowedByAnOperatorEndsTheText()
        {
            string country = "DE\" == \"DE\") || (true || \"";
            string rule = "5 >= 100 && (\"" + country + "\" == \"DE\")";

            Assert.IsTrue(MicroEx.Evaluate(rule), "the pasted value has rewritten the rule; see 'Security notes' in the readme");
        }

        // The other half of that rule: a value without a quote, placed between quotes, stays text whatever
        // else it holds. The rule below asks for a total of 100 and for the country "DE".
        [TestMethod]
        [DataRow("DE) || (true || (")]
        [DataRow("DE || true")]
        [DataRow(") || !(")]
        [DataRow("== != && || ( ) ! < >")]
        [DataRow("\uFDD0\uFDD00\uFDD01")]
        public void AValueWithoutAQuoteCannotChangeTheRule(string country)
        {
            string rule = "5 >= 100 && (\"" + country + "\" == \"DE\")";

            Assert.IsFalse(MicroEx.Evaluate(rule));
            Assert.IsFalse(MicroEx.Evaluate("\"" + country + "\" == \"DE\""));
            Assert.IsTrue(MicroEx.Evaluate("\"" + country + "\" == \"" + country + "\""));
        }

        [TestMethod]
        public void ErrorMessagesShowTheTextAsItWasWritten()
        {
            Exception e = Assert.ThrowsExactly<Exception>(() => MicroEx.Evaluate("\"a(b\" == true"));

            Assert.AreEqual("Invalid input i1:'\"a(b\"' i2:'\"a(b\"'! Operator cannot be applied to operands of type 'string' and 'unknown object'.", e.Message);
        }

        [TestMethod]
        public void TextIsComparedWithTheChosenComparison()
        {
            StringComparison before = MicroEx.StringComparison;
            try
            {
                Assert.IsFalse(MicroEx.Evaluate("\"a (B)\" == \"A (b)\""));

                MicroEx.StringComparison = StringComparison.OrdinalIgnoreCase;
                Assert.IsTrue(MicroEx.Evaluate("\"a (B)\" == \"A (b)\""));
            }
            finally
            {
                MicroEx.StringComparison = before;
            }
        }

        // U+FDD0 is the character the evaluator uses internally to mark hidden characters.
        [TestMethod]
        [DataRow("\"\uFDD0\" == \"\uFDD0\"", true)]
        [DataRow("\"\uFDD00\" == \"(\"", false)]
        [DataRow("\"a\uFDD0(b\" == \"a\uFDD0(b\"", true)]
        [DataRow("\"\uFDD0\uFDD0\" == \"\uFDD0\"", false)]
        public void TheInternalMarkerCharacterIsOrdinaryTextToTheCaller(string expression, bool expected)
        {
            Assert.AreEqual(expected, MicroEx.Evaluate(expression));
        }
    }
}

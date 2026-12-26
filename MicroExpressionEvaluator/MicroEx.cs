//
//     Webermania
//     © 2021-2026 Christopher Weber
//     Apache-2.0 License
//     https://github.com/webermania/MicroExpressionEvaluator
//     https://www.nuget.org/packages/MicroExpressionEvaluator
//
//     This ("MicroExpressionEvaluator") interprets and evaluates logic expressions represented as
//     string and returns evaluation success or throws Exception with clear Error message.
//

using System;
using System.Linq;
using System.Text;

namespace MicroExpressionEvaluator
{
    /// <summary>
    /// Evaluates logic expressions given as text, such as (7 &lt;= 8) &amp;&amp; "a" == "a", to true or false.
    /// </summary>
    public static class MicroEx
    {
        /// <summary>
        /// How two strings are compared by == and !=. Ordinal unless set. One value for the whole process:
        /// set it once at start, not per call.
        /// </summary>
        public static StringComparison StringComparison { get; set; } = StringComparison.Ordinal;

        // Brackets and operator characters inside quoted text are text. While an expression is evaluated
        // they are written as Escape plus a digit, so that no step below takes them for structure.
        private const string Structural = "()|&!=<>";
        private const char Escape = '\uFDD0'; // a Unicode noncharacter, it is in no text by accident

        /// <summary>
        /// interprets and evaluates logic expressions represented as string
        /// </summary>
        /// <param name="expression">Input expression such as ("text123" == "text123") &amp;&amp; (7 &lt;= 8)</param>
        /// <returns>returns evaluation success as bool or throws Exception with a clear Error message</returns>
        public static bool Evaluate(string expression)
        {
            return string.IsNullOrWhiteSpace(expression)
                ? throw new Exception("Invalid input! Empty expression.")
                : SimplifyAndSolveExpression(HideQuotedText(expression));
        }

        /// <summary>
        ///     Quoted text begins at a " that starts a value and ends at the next " that is followed by an
        ///     operator, a ) or the end of the expression. Whatever is in between is text: brackets, operators
        ///     and further quotes.
        /// </summary>
        private static string HideQuotedText(string expr)
        {
            if (expr.IndexOf('"') == -1 && expr.IndexOf(Escape) == -1)
            {
                return expr;
            }

            StringBuilder hidden = null; // stays null as long as the expression needs no change
            int closingQuote = -1;
            bool quotesCanClose = true;

            for (int i = 0; i < expr.Length; i++)
            {
                char c = expr[i];

                if (i > closingQuote && c == '"' && quotesCanClose && StartsValue(expr, i))
                {
                    closingQuote = FindClosingQuote(expr, i + 1);
                    quotesCanClose = closingQuote != -1;
                }

                int structural = i < closingQuote ? Structural.IndexOf(c) : -1;
                if (structural != -1 || c == Escape)
                {
                    hidden = hidden ?? new StringBuilder(expr, 0, i, expr.Length + 16);
                    hidden.Append(Escape).Append(structural != -1 ? (char)('0' + structural) : Escape);
                }
                else
                {
                    hidden?.Append(c);
                }
            }

            return hidden == null ? expr : hidden.ToString();
        }

        private static bool StartsValue(string expr, int quote)
        {
            int before = quote - 1;
            while (before >= 0 && char.IsWhiteSpace(expr[before]))
            {
                before--;
            }

            return before < 0 || "(|&=<>".IndexOf(expr[before]) != -1;
        }

        private static int FindClosingQuote(string expr, int start)
        {
            for (int quote = expr.IndexOf('"', start); quote != -1; quote = expr.IndexOf('"', quote + 1))
            {
                int after = quote + 1;
                while (after < expr.Length && char.IsWhiteSpace(expr[after]))
                {
                    after++;
                }

                if (after == expr.Length)
                {
                    return quote;
                }

                char c = expr[after];
                char next = after + 1 < expr.Length ? expr[after + 1] : ' ';

                if (c == ')' || c == '<' || c == '>' || (c == '|' && next == '|') || (c == '&' && next == '&')
                    || ((c == '=' || c == '!') && next == '='))
                {
                    return quote;
                }
            }

            return -1;
        }

        /// <summary>
        ///     Gives text that went through HideQuotedText its original form back, for comparing and for messages.
        /// </summary>
        private static string Reveal(string text)
        {
            if (text.IndexOf(Escape) == -1)
            {
                return text;
            }

            StringBuilder revealed = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == Escape && i + 1 < text.Length)
                {
                    char next = text[++i];
                    c = next == Escape ? Escape : Structural[next - '0'];
                }

                revealed.Append(c);
            }

            return revealed.ToString();
        }

        private static bool ContainsAnyOperators(string expr)
        {
            return new[] { "||", "&&", "!=", "==", "<=", ">=", "<", ">" }.Any(expr.Contains);
        }

        /// <summary>
        ///     Solves nested groups from the ((((inside)))) out
        /// </summary>
        private static bool SimplifyAndSolveExpression(string expr)
        {
            // One group per round. A loop and not a call per group, so that the number of groups is not
            // limited by the stack of the calling thread.
            while (true)
            {
                int openBracket = expr.IndexOf('(');
                int closeBracket = expr.IndexOf(')');

                if (openBracket != -1 && closeBracket == -1)
                {
                    throw new Exception($"Invalid input:'{Reveal(expr)}'! ) expected.");
                }

                if (openBracket == -1 && closeBracket != -1)
                {
                    throw new Exception($"Invalid input:'{Reveal(expr)}'! ( expected.");
                }

                if (openBracket == -1)
                {
                    return SplitAndValidateLogicalOperators(expr);
                }

                // the first ) ends a (group) that has (no (deeper nested) group); it begins after the last ( before it
                int groupStart = expr.LastIndexOf('(', closeBracket) + 1;

                if (groupStart == closeBracket)
                {
                    int nextOpenBracket = expr.IndexOf('(', closeBracket);
                    string rest = nextOpenBracket == -1
                        ? expr.Substring(closeBracket)
                        : expr.Substring(closeBracket, nextOpenBracket - closeBracket);

                    throw rest.Length > 1
                        ? new Exception($"Invalid input:'{Reveal(rest)}'! ( expected.")
                        : new Exception("Invalid input! Group has no value ().");
                }

                string subExpr = expr.Substring(groupStart, closeBracket - groupStart);
                bool subResult = SplitAndValidateLogicalOperators(subExpr);

                string simplifiedExpr = expr.Replace($"({subExpr})", subResult.ToString().ToLower());
                if (simplifiedExpr == expr)
                {
                    // the ) had no ( before it: nothing was replaced and the next round would be this one again
                    throw new Exception($"Invalid input:'{Reveal(expr)}'! ( expected.");
                }

                expr = simplifiedExpr;
            }
        }

        /// <summary>
        ///     Fast and simple way to split into only two pieces
        /// </summary>
        /// <param name="source">string to be split</param>
        /// <param name="separator">what to split by</param>
        /// <returns>string array of result(s)</returns>
        private static string[] SplitOnce(string source, string separator)
        {
            if (string.IsNullOrEmpty(source))
            {
                return Array.Empty<string>();
            }

            if (string.IsNullOrEmpty(separator))
            {
                return new string[] { source.Trim() };
            }

            int position = source.IndexOf(separator, StringComparison.Ordinal);
            if (position == -1)
            {
                return new string[] { source.Trim() };
            }

            string before = source.Substring(0, position);
            string after = source.Substring(position + separator.Length);

            return new string[] { before.Trim(), after.Trim() };
        }

        /// <summary>
        ///     Splits the problem respecting the correct operator precedence.
        ///     (Tested against C# implementation.)
        /// </summary>
        private static bool SplitAndValidateLogicalOperators(string expr)
        {
            // ||
            if (!string.IsNullOrEmpty(expr) && expr.IndexOf("||", StringComparison.Ordinal) != -1)
            {
                return SolveParts(expr, "||", stopAt: true);
            }

            // &&
            if (!string.IsNullOrEmpty(expr) && expr.IndexOf("&&", StringComparison.Ordinal) != -1)
            {
                return SolveParts(expr, "&&", stopAt: false);
            }

            // != and ==
            // A chain is grouped from the right: a == b != c is a == (b != c), and the left sides are solved
            // on the way in. For bools == and != give the same result in any grouping, so the left sides
            // are folded into one value as they come; a chain of any length needs no deeper stack.
            bool leftSides = true;
            while (true)
            {
                bool notEqual = true;
                string[] parts = SplitOnce(expr, "!=");
                if (parts.Length < 2)
                {
                    notEqual = false;
                    parts = SplitOnce(expr, "==");
                }

                if (parts.Length < 2)
                {
                    return leftSides == SolveComparison(expr);
                }

                bool part1GoesDeeper = ContainsAnyOperators(parts[0]);
                bool part2GoesDeeper = ContainsAnyOperators(parts[1]);

                if (!part1GoesDeeper && !part2GoesDeeper)
                {
                    return leftSides == (ValidateEquality(parts[0], parts[1]) != notEqual);
                }

                bool resultPart1 = part1GoesDeeper ? SimplifyAndSolveExpression(parts[0]) : ValidateBool(parts[0]);
                leftSides = leftSides == (resultPart1 != notEqual);

                if (!part2GoesDeeper)
                {
                    return leftSides == ValidateBool(parts[1]);
                }

                expr = parts[1];
            }
        }

        /// <summary>
        ///     Solves the parts between the separators from left to right and stops at the first part
        ///     that decides the result: a true part for ||, a false part for &amp;&amp;.
        /// </summary>
        private static bool SolveParts(string expr, string separator, bool stopAt)
        {
            int start = 0;
            while (true)
            {
                int position = expr.IndexOf(separator, start, StringComparison.Ordinal);
                string part = position == -1 ? expr.Substring(start) : expr.Substring(start, position - start);

                if (SimplifyAndSolveExpression(part.Trim()) == stopAt)
                {
                    return stopAt;
                }

                if (position == -1)
                {
                    return !stopAt;
                }

                start = position + separator.Length;
            }
        }

        private static bool SolveComparison(string expr)
        {
            // >=
            string[] op5 = SplitOnce(expr, ">=");
            if (op5.Length > 1)
            {
                bool part1GoesDeeper = ContainsAnyOperators(op5[0]);
                bool part2GoesDeeper = ContainsAnyOperators(op5[1]);

                return part1GoesDeeper || part2GoesDeeper
                    ? throw new Exception(
                        $"Invalid input:'{Reveal(expr)}'! Operator '>=' cannot be applied to operands of type 'bool' and 'object'.")
                    : ToDecimal(op5[0]) >= ToDecimal(op5[1]);
            }

            // <=
            string[] op6 = SplitOnce(expr, "<=");
            if (op6.Length > 1)
            {
                bool part1GoesDeeper = ContainsAnyOperators(op6[0]);
                bool part2GoesDeeper = ContainsAnyOperators(op6[1]);

                return part1GoesDeeper || part2GoesDeeper
                    ? throw new Exception(
                        $"Invalid input:'{Reveal(expr)}'! Operator '<=' cannot be applied to operands of type 'bool' and 'unknown object'.")
                    : ToDecimal(op6[0]) <= ToDecimal(op6[1]);
            }

            // >
            string[] op7 = SplitOnce(expr, ">");
            if (op7.Length > 1)
            {
                bool part1GoesDeeper = ContainsAnyOperators(op7[0]);
                bool part2GoesDeeper = ContainsAnyOperators(op7[1]);

                return part1GoesDeeper || part2GoesDeeper
                    ? throw new Exception(
                        $"Invalid input:'{Reveal(expr)}'! Operator '>' cannot be applied to operands of type 'bool' and 'unknown object'.")
                    : ToDecimal(op7[0]) > ToDecimal(op7[1]);
            }

            // <
            string[] op8 = SplitOnce(expr, "<");
            if (op8.Length > 1)
            {
                bool part1GoesDeeper = ContainsAnyOperators(op8[0]);
                bool part2GoesDeeper = ContainsAnyOperators(op8[1]);

                return part1GoesDeeper || part2GoesDeeper
                    ? throw new Exception(
                        $"Invalid input:'{Reveal(expr)}'! Operator '<' cannot be applied to operands of type 'bool' and 'unknown object'.")
                    : ToDecimal(op8[0]) < ToDecimal(op8[1]);
            }

            return ValidateBool(expr);
        }

        private static decimal ToDecimal(string val)
        {
            return Convert.ToDecimal(Reveal(val));
        }

        private static bool ValidateBool(string val)
        {
            if (string.IsNullOrEmpty(val))
            {
                throw new ArgumentException("Input string is null or empty.");
            }

            val = val.Trim();

            if (val.Length == 0)
            {
                throw new ArgumentException("Input string is only whitespace.");
            }

            // every leading ! turns the result around once; counted here, not solved one inside the other
            bool negated = false;
            int start = 0;
            while (val[start] == '!')
            {
                negated = !negated;
                start++;

                if (start == val.Length)
                {
                    throw new ArgumentException("Input string is null or empty.");
                }

                while (char.IsWhiteSpace(val[start]))
                {
                    start++;
                }
            }

            val = val.Substring(start);

            // Using StringComparison.OrdinalIgnoreCase for case-insensitive comparison
            bool result = val.Equals("true", StringComparison.OrdinalIgnoreCase) || (val.Equals("false", StringComparison.OrdinalIgnoreCase)
                    ? false
                    : throw new ArgumentException($"String '{Reveal(val)}' was not recognized as a valid Boolean."));

            return result != negated;
        }

        // Character by character: a comparison by the rules of a language does not find the quote
        // in front of an accent that stands alone, and what it does depends on the runtime.
        private static bool IsInQuotes(string val)
        {
            return val.Length > 0 && val[0] == '"' && val[val.Length - 1] == '"';
        }

        private static bool ValidateEquality(string val1, string val2)
        {
            val1 = val1.Trim();
            val2 = val2.Trim();

            bool val1HasStringFlag = IsInQuotes(val1);
            bool val2HasStringFlag = IsInQuotes(val2);

            if (val1HasStringFlag != val2HasStringFlag)
            {
                throw new Exception(
                    $"Invalid input i1:'{Reveal(val1)}' i2:'{Reveal(val1)}'! Operator cannot be applied to operands of type 'string' and 'unknown object'.");
            }

            if (val1HasStringFlag)
            {
                return Reveal(val1).Equals(Reveal(val2), StringComparison);
            }

            bool val1IsDec = decimal.TryParse(val1, out decimal val1Dec);
            bool val2IsDec = decimal.TryParse(val2, out decimal val2Dec);

            return val1IsDec != val2IsDec
                ? throw new Exception(
                    $"Invalid input i1:'{Reveal(val1)}' i2:'{Reveal(val1)}'! Operator cannot be applied to operands of type 'decimal' and 'unknown object'.")
                : val1IsDec ? val1Dec == val2Dec : ValidateBool(val1) == ValidateBool(val2);
        }
    }
}

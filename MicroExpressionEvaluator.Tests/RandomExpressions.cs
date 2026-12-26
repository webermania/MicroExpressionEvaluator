using System.Collections.Generic;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     Random well-formed expressions from a small grammar. The same seed gives the same expressions on
    ///     every runtime, because the random numbers are made here (SplitMix64) and not by the runtime.
    /// </summary>
    internal sealed class RandomExpressions
    {
        private static readonly string[] Numbers = { "0", "1", "2", "3", "10", "-1", "-2", "0.5", "1.5", "2.5", "-0.5", "1.0", "2.0", "0.25", "10.5" };
        private static readonly string[] PlainStrings = { "\"a\"", "\"b\"", "\"A\"", "\"abc\"", "\"x1\"", "\"true\"", "\"1\"", "\"\"" };

        // Text that holds what is structure outside of text. No quote and no backslash, so that the text
        // means the same to the C# compiler.
        private static readonly string[] StringsWithStructure =
        {
            "\"(\"", "\")\"", "\")(\"", "\"a(b\"", "\"a) (b\"", "\"(true)\"", "\"x || y\"", "\"a && b\"", "\"a == b\"", "\"a != b\"",
            "\"||\"", "\"&&\"", "\"==\"", "\"!=\"", "\"!x\"", "\"<b>\"", "\"1 < 2\"", "\"2 >= 1\"", "\"true\"", "\"a\"", "\"\"", "\" \"",
        };

        private static readonly string[] Comparisons = { "<", "<=", ">", ">=", "==", "!=" };
        private static readonly string[] Equalities = { "==", "!=" };
        private static readonly string[] Logical = { "&&", "||" };
        private static readonly string[] AllOperators = { "||", "&&", "!=", "==", ">=", "<=", ">", "<" };

        private readonly string[] Strings;
        private ulong state;

        public RandomExpressions(ulong seed, bool textWithStructure = false)
        {
            state = seed;
            Strings = textWithStructure ? StringsWithStructure : PlainStrings;
        }

        /// <summary>
        ///     Three kinds, perKind different expressions of each, in this order:
        ///     1. every operand has the type its operator needs, brackets only around boolean parts;
        ///     2. the same, with brackets also around single numbers and strings;
        ///     3. any operand next to any operator, most of which C# rejects.
        ///     In kinds 1 and 2 brackets are left out at random, so the text may group differently than the
        ///     tree it was written from. That is the point: operator order decides.
        /// </summary>
        public List<string> Generate(int perKind)
        {
            List<string> all = new List<string>();
            for (int kind = 1; kind <= 3; kind++)
            {
                HashSet<string> seen = new HashSet<string>();
                for (int attempts = 0; seen.Count < perKind && attempts < perKind * 200; attempts++)
                {
                    int depth = 1 + Next(4);
                    string expression = kind == 3 ? Any(depth, true, out _) : Bool(depth, kind, out _);
                    if (seen.Add(expression))
                    {
                        all.Add(expression);
                    }
                }
            }

            return all;
        }

        private string Bool(int depth, int kind, out bool atom)
        {
            atom = false;
            int choice = depth <= 0 ? 0 : Next(100);
            if (choice < 10)
            {
                atom = true;
                return BoolLiteral();
            }

            if (choice < 20)
            {
                atom = true;
                return "!(" + Bool(depth - 1, kind, out _) + ")";
            }

            if (choice < 50)
            {
                return Binary(BoolOperand(depth, kind), Pick(Logical), BoolOperand(depth, kind));
            }

            if (choice < 70)
            {
                return Binary(BoolOperand(depth, kind), Pick(Equalities), BoolOperand(depth, kind));
            }

            if (choice < 90)
            {
                return Binary(Value(Numbers, kind), Pick(Comparisons), Value(Numbers, kind));
            }

            return Binary(Value(Strings, kind), Pick(Equalities), Value(Strings, kind));
        }

        private string BoolOperand(int depth, int kind)
        {
            string operand = Bool(depth - 1, kind, out bool atom);
            return Chance(atom ? 10 : 45) ? "(" + operand + ")" : operand;
        }

        private string Value(string[] pool, int kind)
        {
            string value = Pick(pool);
            return kind == 2 && Chance(30) ? "(" + value + ")" : value;
        }

        private string Any(int depth, bool root, out bool atom)
        {
            atom = false;
            if (!root && (depth <= 0 || Chance(25)))
            {
                atom = true;
                int choice = Next(100);
                return choice < 50 ? BoolLiteral() : choice < 80 ? Pick(Numbers) : Pick(Strings);
            }

            if (!root && Chance(8))
            {
                atom = true;
                return "!(" + Any(depth - 1, false, out _) + ")";
            }

            return Binary(AnyOperand(depth), Pick(AllOperators), AnyOperand(depth));
        }

        private string AnyOperand(int depth)
        {
            string operand = Any(depth - 1, false, out bool atom);
            return !atom && Chance(45) ? "(" + operand + ")" : operand;
        }

        private string BoolLiteral()
        {
            string literal = Chance(50) ? "true" : "false";
            return Chance(15) ? "!" + literal : literal;
        }

        private string Binary(string left, string op, string right)
        {
            string space = Chance(12) ? "" : " ";
            return left + space + op + space + right;
        }

        private string Pick(string[] pool)
        {
            return pool[Next(pool.Length)];
        }

        private bool Chance(int percent)
        {
            return Next(100) < percent;
        }

        private int Next(int below)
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

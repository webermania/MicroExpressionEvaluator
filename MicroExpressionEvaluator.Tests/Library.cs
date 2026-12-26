using System;
using System.Globalization;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     What the library does with an expression, as one line of text: "True", "False" or "throws Type: message".
    /// </summary>
    internal static class Library
    {
        public static string Outcome(string expression)
        {
            return Outcome(expression, MicroEx.Evaluate);
        }

        public static string Outcome(string expression, Func<string, bool> evaluate)
        {
            try
            {
                return evaluate(expression) ? "True" : "False";
            }
            catch (Exception e) when (e is FormatException || e is OverflowException)
            {
                // thrown by the runtime's number conversion; its wording differs between .NET versions
                return "throws " + e.GetType().Name;
            }
            catch (Exception e)
            {
                return "throws " + e.GetType().Name + ": " + e.Message;
            }
        }

        /// <summary>
        ///     False on a runtime that runs without culture data (invariant globalization), where every
        ///     culture reads numbers the same way or cannot be created at all.
        /// </summary>
        public static bool HasCultureData()
        {
            try
            {
                return new CultureInfo("de-DE").NumberFormat.NumberDecimalSeparator == ",";
            }
            catch (CultureNotFoundException)
            {
                return false;
            }
        }

        /// <summary>
        ///     Runs an action with the given culture on the calling thread. Numbers in an expression are read
        ///     with that culture.
        /// </summary>
        public static void WithCulture(string name, Action action)
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = name.Length == 0 ? CultureInfo.InvariantCulture : new CultureInfo(name);
            try
            {
                action();
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     One line of a case file in Data/: an expression, what the C# compiler makes of it, and what the
    ///     library does with it.
    /// </summary>
    internal sealed class Case
    {
        public string Id;
        public string Expression;

        /// <summary>"True", "False", "not a bool", "rejected", or "-" where the compiler cannot be asked.</summary>
        public string Compiler;

        /// <summary>Outcome under the invariant and the English culture.</summary>
        public string Library;

        /// <summary>Outcome under the German culture, where numbers are written 1.234,5.</summary>
        public string LibraryGerman;
    }

    internal static class CaseFile
    {
        /// <summary>
        ///     Columns, separated by tabs: id, expression (written as a JSON string), compiler, library, and
        ///     library under de-DE where that differs. Lines that start with # are comments. Characters outside
        ///     printable ASCII are written as \uXXXX, so that they can be seen.
        /// </summary>
        public static List<Case> Read(string name)
        {
            List<Case> cases = new List<Case>();
            foreach (string line in File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Data", name), Encoding.UTF8))
            {
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                string[] columns = line.Split('\t');
                cases.Add(new Case
                {
                    Id = columns[0],
                    Expression = FromJson(columns[1]),
                    Compiler = columns[2],
                    Library = Unescape(columns[3]),
                    LibraryGerman = Unescape(columns.Length > 4 && columns[4].Length > 0 ? columns[4] : columns[3]),
                });
            }

            return cases;
        }

        private static string FromJson(string json)
        {
            return json == "null" ? null : Unescape(json.Substring(1, json.Length - 2));
        }

        // \\ \" \n \r \t and \uXXXX, as in JSON. The files hold nothing but printable ASCII.
        private static string Unescape(string escaped)
        {
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < escaped.Length; i++)
            {
                if (escaped[i] != '\\')
                {
                    text.Append(escaped[i]);
                    continue;
                }

                char code = escaped[++i];
                switch (code)
                {
                    case 'n': text.Append('\n'); break;
                    case 'r': text.Append('\r'); break;
                    case 't': text.Append('\t'); break;
                    case 'u':
                        text.Append((char)int.Parse(escaped.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: text.Append(code); break; // \" and \\
                }
            }

            return text.ToString();
        }
    }
}

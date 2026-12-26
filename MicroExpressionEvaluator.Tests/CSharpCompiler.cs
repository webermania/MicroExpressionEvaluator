using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MicroExpressionEvaluator.Tests
{
    /// <summary>
    ///     Asks the C# compiler what an expression is. The library promises the operator order of C#; this is
    ///     the reference it is held against.
    /// </summary>
    internal static class CSharpCompiler
    {
        public const string Rejected = "rejected";
        public const string NotABool = "not a bool";
        public const string CannotBeAsked = "-";

        private const int BatchSize = 500;

        private static readonly MetadataReference[] References =
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        };

        /// <summary>
        ///     Returns for every expression "True", "False", "not a bool" (it compiles to something else),
        ///     "rejected" (it does not compile) or "-" (empty text, nothing to ask).
        /// </summary>
        public static string[] Ask(IReadOnlyList<string> expressions)
        {
            string[] answers = new string[expressions.Count];
            int batches = (expressions.Count + BatchSize - 1) / BatchSize;
            Parallel.For(0, batches, batch =>
            {
                int first = batch * BatchSize;
                AskBatch(expressions, first, Math.Min(BatchSize, expressions.Count - first), answers);
            });
            return answers;
        }

        // Every expression becomes a method of its own, in a syntax tree of its own, so that a fault in one
        // cannot be blamed on another. What compiles is put into one assembly and run.
        private static void AskBatch(IReadOnlyList<string> expressions, int first, int count, string[] answers)
        {
            Dictionary<SyntaxTree, int> indexOfTree = new Dictionary<SyntaxTree, int>();
            for (int i = first; i < first + count; i++)
            {
                if (string.IsNullOrWhiteSpace(expressions[i]))
                {
                    answers[i] = CannotBeAsked;
                    continue;
                }

                // the text has to be one expression, all of it: "true;" and "1,5" are not
                if (SyntaxFactory.ParseExpression(expressions[i]).ContainsDiagnostics)
                {
                    answers[i] = Rejected;
                    continue;
                }

                string source = "public static class Expression" + i + " { public static object Value() { return\n" + expressions[i] + "\n; } }";
                indexOfTree.Add(CSharpSyntaxTree.ParseText(source), i);
            }

            CSharpCompilation compilation = CSharpCompilation.Create("Expressions" + first, indexOfTree.Keys, References,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            foreach (SyntaxTree tree in indexOfTree.Keys.ToArray())
            {
                if (compilation.GetSemanticModel(tree).GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
                {
                    answers[indexOfTree[tree]] = Rejected;
                    compilation = compilation.RemoveSyntaxTrees(tree);
                    indexOfTree.Remove(tree);
                }
            }

            MemoryStream image = new MemoryStream();
            if (!compilation.Emit(image).Success)
            {
                throw new InvalidOperationException("Expressions that compile one by one do not compile together.");
            }

            Assembly assembly = Assembly.Load(image.ToArray());
            foreach (int i in indexOfTree.Values)
            {
                object value = assembly.GetType("Expression" + i).GetMethod("Value").Invoke(null, null);
                answers[i] = value is bool result ? (result ? "True" : "False") : NotABool;
            }
        }
    }
}

// Time and memory of one evaluation, for this version and for 1.0.4, as a Markdown table.
//
//     dotnet run -c Release --project Benchmark
//
// Each figure is the median of seven rounds after a warm-up. Both versions are built for .NET Standard
// 2.0, as the package is. Everything runs on one thread with a large stack, because 1.0.4 needs about
// 1 KiB of stack per term and would end the process otherwise.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using MicroExpressionEvaluator;
using MicroExpressionEvaluator.Tests.Earlier;

var cases = new (string Name, string Expression)[]
{
    ("`7 > -7`", "7 > -7"),
    ("`120.50 >= 100 && (\"DE\" == \"DE\" \\|\\| \"DE\" == \"AT\")`", "120.50 >= 100 && (\"DE\" == \"DE\" || \"DE\" == \"AT\")"),
    ("`false != true && !(-0.2 <= 0.1 \\|\\| \"a\" == \"b\")`", "false != true && !(-0.2 <= 0.1 || \"a\" == \"b\")"),
    ("`(\"text123\" == \"text123\") && (7.00000 < 7.00001)`", "(\"text123\" == \"text123\") && (7.00000 < 7.00001)"),
    ("`(false \\|\\| (true == (false \\|\\| (true == (false \\|\\| true)))))`", "(false || (true == (false || (true == (false || true)))))"),
    ("100 ids: `-1 == 0 \\|\\| -1 == 1 \\|\\| …`", Join(100, " || ", i => "-1 == " + i)),
    ("1,000 ids", Join(1000, " || ", i => "-1 == " + i)),
    ("10,000 ids", Join(10000, " || ", i => "-1 == " + i)),
    ("1,000 comparisons: `1 < 2 && 1 < 2 && …`", Join(1000, " && ", i => "1 < 2")),
    ("10,000 comparisons", Join(10000, " && ", i => "1 < 2")),
    ("100 groups: `(0 < 1) && (1 < 2) && …`", Join(100, " && ", i => "(" + i + " < " + (i + 1) + ")")),
    ("1,000 groups", Join(1000, " && ", i => "(" + i + " < " + (i + 1) + ")")),
    ("1,000 nested brackets: `((( … true … )))`", new string('(', 1000) + "true" + new string(')', 1000)),
    ("1,000 booleans in a chain: `true == true != false == …`", Chain(1000)),
    ("two texts of 1,000 characters", "\"" + new string('a', 1000) + "\" == \"" + new string('a', 1000) + "\""),
};

var thread = new Thread(() =>
{
    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}");
    Console.WriteLine();
    Console.WriteLine("| Expression | Characters | 1.0.4 | This version | 1.0.4 allocates | This version allocates |");
    Console.WriteLine("|---|---:|---:|---:|---:|---:|");

    foreach (var (name, expression) in cases)
    {
        bool earlierResult = MicroEx104.Evaluate(expression);
        bool result = MicroEx.Evaluate(expression);
        if (earlierResult != result)
        {
            throw new InvalidOperationException($"The two versions disagree on {name}.");
        }

        var earlier = Measure(MicroEx104.Evaluate, expression);
        var current = Measure(MicroEx.Evaluate, expression);
        Console.WriteLine($"| {name} | {expression.Length:N0} | {Time(earlier.Microseconds)} | {Time(current.Microseconds)} | {Size(earlier.Bytes)} | {Size(current.Bytes)} |");
    }
}, 256 * 1024 * 1024);
thread.Start();
thread.Join();

static (double Microseconds, long Bytes) Measure(Func<string, bool> evaluate, string expression)
{
    // Warm up until the runtime has compiled the code for good, at least 200 ms.
    var clock = Stopwatch.StartNew();
    int warmUp = 0;
    while (clock.ElapsedMilliseconds < 200 || warmUp < 3)
    {
        evaluate(expression);
        warmUp++;
    }

    int repeats = Math.Max(1, (int)(warmUp * 50L / Math.Max(1, clock.ElapsedMilliseconds))); // about 50 ms a round

    long before = GC.GetAllocatedBytesForCurrentThread();
    evaluate(expression);
    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;

    var rounds = new double[7];
    for (int round = 0; round < rounds.Length; round++)
    {
        clock.Restart();
        for (int i = 0; i < repeats; i++)
        {
            evaluate(expression);
        }

        rounds[round] = clock.Elapsed.TotalMilliseconds * 1000 / repeats;
    }

    Array.Sort(rounds);
    return (rounds[rounds.Length / 2], bytes);
}

static string Join(int count, string separator, Func<int, string> term)
{
    return string.Join(separator, Enumerable.Range(0, count).Select(term));
}

static string Chain(int count)
{
    var chain = new System.Text.StringBuilder("true");
    for (int i = 1; i < count; i++)
    {
        chain.Append(i % 2 == 0 ? " == " : " != ").Append(i % 3 == 0 ? "true" : "false");
    }

    return chain.ToString();
}

static string Time(double microseconds)
{
    return microseconds < 1000
        ? microseconds.ToString(microseconds < 10 ? "0.00" : "0.0", CultureInfo.InvariantCulture) + " µs"
        : (microseconds / 1000).ToString(microseconds < 10000 ? "0.00" : "0.0", CultureInfo.InvariantCulture) + " ms";
}

static string Size(long bytes)
{
    return bytes < 1024 * 1024
        ? (bytes / 1024.0).ToString("#,0.0", CultureInfo.InvariantCulture) + " KiB"
        : (bytes / 1024.0 / 1024.0).ToString("#,0.0", CultureInfo.InvariantCulture) + " MiB";
}

# MicroExpressionEvaluator

Evaluates a logical expression given as text, such as `120.50 >= 100 && ("DE" == "DE" || "DE" == "AT")`, to `true` or
`false`. One C# file, no dependencies, no scripting engine: the text can compare values and nothing else.

[![CI](https://github.com/webermania/MicroExpressionEvaluator/actions/workflows/ci.yml/badge.svg)](https://github.com/webermania/MicroExpressionEvaluator/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/MicroExpressionEvaluator.svg)](https://www.nuget.org/packages/MicroExpressionEvaluator)
[![License: Apache-2.0](https://img.shields.io/badge/License-Apache--2.0-blue.svg)](https://github.com/webermania/MicroExpressionEvaluator/blob/master/LICENSE)

```csharp
using MicroExpressionEvaluator;

bool a = MicroEx.Evaluate("7 > -7");                                              // true
bool b = MicroEx.Evaluate("120.50 >= 100 && (\"DE\" == \"DE\" || \"DE\" == \"AT\")");  // true
bool c = MicroEx.Evaluate("false != true && !(-0.2 <= 0.1 || \"a\" == \"b\")");       // false
```

```console
$ dotnet add package MicroExpressionEvaluator
```

One package for .NET Framework 4.7.2 and later and for current .NET (.NET Standard 2.0). It replaces
`MicroExpressionEvaluatorDotNetFramework`; coming from that package, the namespace is now `MicroExpressionEvaluator`.
2.0.0 is a major version: what code written against the earlier packages can notice is in the
[upgrade notes](https://github.com/webermania/MicroExpressionEvaluator/blob/master/CHANGELOG.md#upgrading-from-a-package-on-nuget).

## Who it is for

You let people define rules as text (in a web form, a configuration file, a database row) and a service has to decide
whether a rule holds: is this order above the limit, is this ticket in one of these states, does this device match this
filter. You want that decision without loading a scripting engine into the service, because a scripting engine can do
far more than compare values.

It is not a calculator and not a language. There is no arithmetic, there are no variables and no functions. If you need
those, use [NCalc](https://github.com/ncalc/ncalc) or a scripting engine.

## What an expression can contain

| | Written as | Notes |
|---|---|---|
| Number | `7`, `-0.2`, `10000000000.00000000001` | read as `decimal`: 28 significant digits, and `0.1` is exactly a tenth |
| Boolean | `true`, `false` | upper or lower case |
| Text | `"text"` | compared for equality only; may contain brackets and operators |
| Group | `( … )` | around a part that is true or false |

Operators, from the one that binds most to the one that binds least, in the order of C#:

| Operator | Meaning | Operands |
|---|---|---|
| `!` | not | boolean |
| `<` `>` `<=` `>=` | comparison | numbers |
| `==` `!=` | equal, not equal | two numbers, two booleans or two texts |
| `&&` | and | booleans; stops at the first `false` |
| `\|\|` | or | booleans; stops at the first `true` |

```text
(true || true) && false                                     False
!true == !(true || false)                                   True
("text123" == "text123") && (7.00000 < 7.00001)             True
(false || (true == (false || (true == (false || true)))))   True
true == true != false                                       True
"Smith (Jr.)" == "Smith (Jr.)" && "R&D" != "R & D"          True
```

Groups in brackets are solved first, all of them, and only then do `&&` and `||` stop early: `true || 1 <` is true,
`true || (1 < )` throws.

Text is compared with `MicroEx.StringComparison`, which is `Ordinal` unless you set it: `"abc" == "ABC"` is false, and
true after `MicroEx.StringComparison = StringComparison.OrdinalIgnoreCase`. The setting is one value for the whole
process: set it once at start, not per call.

## A rule from a form, checked in a service

```csharp
// The rule as an administrator typed it into a form, and as it is stored:
string rule = "{total} >= 100 && (\"{country}\" == \"DE\" || \"{country}\" == \"AT\")";

// In the service, for one order. Both values come from your own data, see "Security notes".
string text = rule
    .Replace("{total}", order.Total.ToString(CultureInfo.InvariantCulture))
    .Replace("{country}", order.CountryCode);

bool freeShipping = EvaluateInvariant(text);

// Numbers are read with the culture of the calling thread (see "Limits"), so fix it for the call:
static bool EvaluateInvariant(string expression)
{
    CultureInfo before = CultureInfo.CurrentCulture;
    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    try { return MicroEx.Evaluate(expression); }
    finally { CultureInfo.CurrentCulture = before; }
}
```

## Errors

Text that cannot be evaluated throws. Catch `Exception`: the type is `Exception`, `ArgumentException`,
`FormatException` or `OverflowException`, depending on where the fault was found.

| Expression | Thrown |
|---|---|
| `(true` | `Exception`: Invalid input:'(true'! ) expected. |
| `true)(` | `Exception`: Invalid input:'true)('! ( expected. |
| `-7 && 7` | `ArgumentException`: String '-7' was not recognized as a valid Boolean. |
| `"text123" == true` | `Exception`: Invalid input i1:'"text123"' i2:'"text123"'! Operator cannot be applied to operands of type 'string' and 'unknown object'. |

## How it works

```text
 "false != true && !(-0.2 <= 0.1 || "a" == "b")"
                    \_______________________/
   1. find a group that has no group inside        -0.2 <= 0.1 || "a" == "b"
   2. split it at the operator that binds least    -0.2 <= 0.1   ||   "a" == "b"
      and evaluate the parts from left to right     true          (not looked at)
   3. put the value in place of the group          false != true && !true
   4. repeat until no group is left                 true && false
                                                    False
```

There is no syntax tree, no compiled code and no cache. Each call works on the text, and the library is one file you
can read in a few minutes.

Before step 1, text in quotes is set aside so that a bracket or an operator inside it is not taken for one. Quoted
text starts at a `"` where a value can start, and ends at the next `"` that is followed by an operator, a `)` or the
end of the expression. So `"5" wide" == "5" wide"` is one comparison of two texts.

## Limits

Each of these is measured, with the test that shows it; see [`TESTING.md`](https://github.com/webermania/MicroExpressionEvaluator/blob/master/TESTING.md).

- **Numbers are read with the culture of the calling thread.** On a German machine `99.50 >= 100` is true, because the
  point is read as a thousands separator. Fix the culture for the call, as in the example above.
- **Text has no escape character.** A text cannot contain a `"` that is followed by an operator or a `)`, such as
  `" ==`: that quote ends it.
- **Brackets go around parts that are true or false**, not around a single number or text: `(1) == 1` throws.
- **Number forms are those of .NET, not of C#:** `1,000 == 1000` is true with an English or neutral culture; `1e3`, hex
  and suffixes such as `1.5m` throw.
- **Chains of `==` and `!=` are for booleans:** `1 == 1 == true` throws, where C# says true.
- **Some faulty input is accepted:** `true ||` is true, because the right side is never looked at; `"a" + "b" == "ab"`
  is false without an error. And because a text may contain quotes, a stray word after a text joins it with the next
  one: `"a" x || "b" == "b"` is the text `a" x || "b` compared with `b`, and false.
- **Invisible characters are characters.** A byte-order mark or a zero width space next to a value makes the
  expression invalid. Trim text that comes from a file or from a form.
- **Length.** Long rules work (20,000 terms are part of the tests), but many bracket groups cost time with the square
  of their number. Refuse rules longer than you expect before they reach the evaluator; figures are in `TESTING.md`.

## Security notes

- **The text cannot run code.** The evaluator has no access to objects, methods, files or the network; it compares
  literals. That is the reason to use it where rules come from people.
- **It does not protect you from text you build yourself.** In the example above the country code is put into the rule
  as text. If that value came from a visitor, `DE" == "DE") || (true || "` would turn the rule into one that is true
  for every order. Only insert values you control, or check them first: a value placed between quotes must not
  contain a `"`, and a value placed as a number must be a number.
- **Neither invalid nor very long text ends the process.** Invalid text throws. Version 1.0.4 could be ended by short
  input such as `true)(`; see the
  [changelog](https://github.com/webermania/MicroExpressionEvaluator/blob/master/CHANGELOG.md).

To report a vulnerability, see [`SECURITY.md`](https://github.com/webermania/MicroExpressionEvaluator/blob/master/SECURITY.md).

## Tested and measured

The reference for "right" is the C# compiler: an expression in this syntax is also a C# expression, so the tests give
the same text to both and compare.

| What | Result |
|---|---|
| Tests in this repository | 65, all pass on .NET 10 and .NET 8 (Linux) and on .NET Framework 4.7.2 (Windows) |
| 3,780 recorded edge cases (operator order, every operator with every pair of types, number forms, text, brackets, faulty input), each compared with the C# compiler | 3,446 same outcome; 306 where one side refuses what the other accepts; 18 where the results differ, each explained; 10 the compiler cannot be asked |
| 24,000 random well-formed expressions, and 12,000 more whose texts hold brackets and operators, compared with the C# compiler | 0 with a different true/false |
| 200,000 random token sequences, most of them faulty, compared with version 1.0.4 | 194,493 same outcome; 278 ended the process in 1.0.4 and throw now; 5,229 differ where quoted text is involved: 5,190 are refused with another message, 30 have a result now, 9 are refused now |
| The demo program's own check: 74 valid and 10 invalid expressions against the C# compiler | 74 of 74 and 10 of 10; apart from its timing figures its output is the same, line by line, as with 1.0.4 |
| Long input on a thread with a 256 KiB stack | 20,000 terms joined by `&&` or `\|\|`, 20,000 nested brackets, 5,000 bracket groups: evaluated. 1.0.4 ended the process from about 300 terms |
| 16 threads at once | same outcomes as one thread |

Measured on 26 December 2026. Every figure, the case files and how to repeat them: [`TESTING.md`](https://github.com/webermania/MicroExpressionEvaluator/blob/master/TESTING.md).

What an evaluation costs, from the benchmark project in this repository (.NET 10, AMD Ryzen 9 7900, both versions
built for .NET Standard 2.0):

| Expression | 1.0.4 | 2.0.0 |
|---|---:|---:|
| `7 > -7` | 0.19 µs | 0.18 µs |
| `120.50 >= 100 && ("DE" == "DE" \|\| "DE" == "AT")` | 0.87 µs | 0.59 µs |
| A list of 1,000 ids joined by `\|\|` | 15.8 ms | 0.17 ms |
| A list of 10,000 ids | 1.8 s, 2.6 GiB allocated | 1.7 ms, 4.5 MiB allocated |
| Two texts of 1,000 characters | 5.4 µs | 6.6 µs |

There is no comparison with other libraries here, because there is no measurement of one in this repository.

## Build and test

```console
$ dotnet build
$ dotnet test
$ dotnet run --project TestAndDemo        # the demo: 84 expressions checked against the C# compiler; Enter ends it
$ dotnet run -c Release --project Benchmark   # this version against 1.0.4
```

Needs the .NET 10 SDK. On Windows the tests run a second time against the library's .NET Framework build.

## What is in the repository

| Path | What it is |
|---|---|
| `MicroExpressionEvaluator/MicroEx.cs` | The library: one file |
| `MicroExpressionEvaluator.Tests/` | The tests, and in `Data/` the recorded cases with the C# compiler's answer to each |
| `MicroExpressionEvaluator.Tests/Earlier/` | The code of 1.0.4, kept to compare against |
| `TestAndDemo/` | The demo program, the library's first test; its code is unchanged |
| `Benchmark/` | Time and memory of this version and of 1.0.4 |
| [`TESTING.md`](https://github.com/webermania/MicroExpressionEvaluator/blob/master/TESTING.md), [`CHANGELOG.md`](https://github.com/webermania/MicroExpressionEvaluator/blob/master/CHANGELOG.md), [`SECURITY.md`](https://github.com/webermania/MicroExpressionEvaluator/blob/master/SECURITY.md) | Every figure and how to repeat it; what changed, and how to upgrade; how to report a vulnerability |

## Ideas, not scheduled

- A setting that reads numbers the same way on every machine, with `.` as the decimal separator, so that the caller
  no longer has to fix the culture.
- An escape for a quote inside text.
- The same evaluator for JavaScript, Python, PHP and Go, with the case files of this repository as the shared test:
  a rule could then be checked in the browser while it is typed, and in the service, with the same result.
- From the first readme: arithmetic (`+ - * / ^ %`), more numeric types and collections, functions and variables. Each
  of these would have to stay inside the limit that makes the library useful: the text can compare values and
  nothing else.

Issues and pull requests are welcome. The most useful report is an expression together with what it returned and
what you expected.

## Background

The library dates from 2021 and is in use in .NET Framework 4.7.2 projects, which is why that framework stays a
first-class target next to current .NET. It was written for rules that are created in a web front end and checked in a
back-end service.

## Licence

Apache-2.0, see [`LICENSE`](https://github.com/webermania/MicroExpressionEvaluator/blob/master/LICENSE).

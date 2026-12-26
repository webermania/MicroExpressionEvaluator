# Testing

How MicroExpressionEvaluator is tested, what the tests found, and how to repeat every figure in the readme.

The reference for "right" is the C# compiler: an expression in this library's syntax is also a C# expression. The
tests give the same text to `MicroEx.Evaluate` and to the compiler (Roslyn) and compare the answers.

```console
$ dotnet test
```

65 tests, about 10 seconds. They need the .NET 10 SDK and nothing else; on Windows they run a second time
against the library's `net472` build, on the .NET Framework that is installed.

| Runtime | Result |
|---|---|
| .NET 10 (runtime 10.0.16), Linux | 65 of 65 |
| .NET 8 (runtime 8.0.34), Linux, with the test project's target set to `net8.0` for the run | 65 of 65 |
| .NET Framework 4.7.2, Windows Server 2019 | 65 of 65 |

## 1. The demo program's own check

`TestAndDemo` is the oldest test here. It evaluates 74 valid expressions and compares each result with the compiler's,
then 10 invalid ones and checks that both sides refuse them: 74 of 74 and 10 of 10 on every runtime above, under
German, English and neutral culture (on .NET Framework under German and English). One of the 74 is written with a
decimal comma, which the compiler reads as a pair of values; the program compares the second.

This check was the gate for version 2.0.0: the program's complete output and the result or error text of each of its
84 expressions were recorded with the code of 1.0.4 (on .NET 8 and on .NET Framework), and compared line by line
after every change, the program's four timing figures left out. Nothing differs.
The 84 expressions are also part of `dotnet test` (`Data/demo.tsv`).

## 2. Edge cases

3,780 cases (3,751 different expressions) in `MicroExpressionEvaluator.Tests/Data/edge-cases.tsv`, one per line: an
id, the expression, the compiler's answer and the library's outcome (the result, or the type of the exception and,
where the library words it, its text). Where the outcome under a German culture is another one, that is recorded too
(41 cases, all of them about numbers). The first two groups were enumerated by a script (every pair and chain of
operators, every operator with every pair of types); the others were written by hand.

| Group | Ids | Cases |
|---|---|---|
| Operator order and chains | `P` | 2,360 |
| Every operator with every pair of types | `T` | 328 |
| Number forms | `L` | 173 |
| Text | `S` | 187 |
| Blanks and layout | `W` | 103 |
| Brackets | `B` | 180 |
| Negation and unsupported operators | `U` | 179 |
| Empty, cut-off and faulty input | `D` | 258 |
| The examples of the 1.0.4 readme | `R` | 12 |

The tests check that every case still has its recorded outcome under neutral, English and German culture, ask the
compiler again and check that the recorded answers are still what it says, and recount the table below.

| Library and compiler | Cases |
|---|---|
| Same result | 1,929 |
| Neither has a true or false (the library throws; the compiler rejects the text or gives another type) | 1,517 |
| Only the compiler has a result | 124 |
| Only the library has a result | 182 |
| Different result | 18 |
| The compiler is not asked (the text is empty or only blanks) | 10 |

"Only the library has a result" is input such as `TRUE` or `1,000`, which C# does not accept. "Only the compiler" is
input such as `1 == 1 == true` or `(1) == 1`; see "Limits" in the readme. The 18 different results:

- 11 are numbers that C# compares as `double` and this library as `decimal`, such as
  `10000000000.00000000000 < 10000000000.00000000001` (true here, false in C#) and
  `9007199254740993.0 == 9007199254740992.0` (false here, true in C#);
- 4 are text written in a way only C# reads, such as `"\u0041" == "A"` or `"""a""" == "a"`;
- 3 are operators on text, such as `"a" + "b" == "ab"` (false here without an error, true in C#).

## 3. Random expressions against the compiler

24,000 well-formed expressions from a generator with a fixed seed (`RandomExpressions.cs`, seed 20261225), three
kinds of 8,000 each, compared with the compiler.

| Outcome | Count |
|---|---|
| Same true/false | 11,480 |
| Both refuse | 7,883 |
| Only this library refuses | 4,041 |
| Only C# refuses | 596 |
| **Different true/false** | **0** |

The texts of that run are plain words. A second run of 12,000 expressions (seed 20261226) uses text that holds
brackets and operators, such as `"a) (b"`, `"x || y"` and `"=="`, which the evaluator has to tell from structure:

| Outcome | Count |
|---|---|
| Same true/false | 5,872 |
| Both refuse | 3,929 |
| Only this library refuses | 1,948 |
| Only C# refuses | 251 |
| **Different true/false** | **0** |

Both tests fail when any expression has a different result.

## 4. Random input against version 1.0.4

The code of 1.0.4 is kept in the test project (`Earlier/MicroEx104.cs`, changed only so that an endless recursion
throws and does not end the test run). 200,000 random sequences of tokens, valid or not, go through both
versions (seed 20261226):

| Outcome | Count |
|---|---|
| Same result, or the same error with the same text | 194,493 |
| 1.0.4 ended the process, 2.0.0 throws | 278 |
| Differs, and the sequence has a bracket or an operator between its first and its last quote | 5,229 |
| Differs for any other reason | 0 |

The test fails when a sequence differs and is in neither of the two named groups. The second group is wider than
"an operator inside a text": it also takes in a sequence such as `"a" x || "b"`, where the operator stands between
two texts. So the test also counts what became of these 5,229:

| What changed | Count |
|---|---|
| Refused by both, with another message | 5,190 |
| Refused by 1.0.4, a result now | 30 |
| A result in 1.0.4, refused now | 9 |
| Another result | 0 |

In 2 of the 5,229 the new outcome is the compiler's and the old one was not; in none is it the other way round. The
other 5,227 are no C# at all. Among the 30 are sequences that are faulty and are read as one text now, such as
`"a" x || "b" == "b"`; see E24 below.

## 5. Long input

`LongInputTests.cs`: each on a thread with a 256 KiB stack, a quarter of the usual one. The column for 1.0.4 was
measured on .NET 8 with a measuring program that is not in this repository.

| Shape | 1.0.4 | 2.0.0 |
|---|---|---|
| `true && true && …`, `false \|\| false \|\| …` | process ends at 284 terms | 20,000 terms evaluated |
| `id == 1 \|\| id == 2 \|\| …` | process ends at 284 | 20,000 evaluated |
| `((((true))))` | process ends at 896 levels | 20,000 evaluated |
| `(0 < 1) && (1 < 2) && …`, every group different | process ends at 216 groups | 5,000 evaluated |
| `true == true == …` (1.0.4), `true == false != true == …` (2.0.0) | process ends at 296 terms | 5,000 evaluated, result checked |
| `!!!!…true` | not measured | 20,000 evaluated |

With the usual 1 MiB stack 1.0.4 ended at about four times these sizes (1,152 terms, 3,648 levels, 880 groups), and
on .NET Framework 4.7.2 at 1,824 terms. The 27 inputs of the test rounds that ended the process are a test of their
own (`Data/ended-the-process-in-1.0.4.txt`): 7 of them have a result now and 20 are refused; the shortest is `true)(`.

Time and memory for one evaluation, from the benchmark project in this repository. Each figure is the median of
seven rounds after a warm-up, on .NET 10. Both versions are built for .NET Standard 2.0, as the package is; 1.0.4 was
a .NET Framework library, and its code uses calls that a build for current .NET would replace by faster ones.

```console
$ dotnet run -c Release --project Benchmark
```

| Expression | Characters | 1.0.4 | This version | 1.0.4 allocates | This version allocates |
|---|---:|---:|---:|---:|---:|
| `7 > -7` | 6 | 0.19 µs | 0.18 µs | 0.7 KiB | 0.6 KiB |
| `120.50 >= 100 && ("DE" == "DE" \|\| "DE" == "AT")` | 47 | 0.87 µs | 0.59 µs | 2.2 KiB | 1.4 KiB |
| `false != true && !(-0.2 <= 0.1 \|\| "a" == "b")` | 45 | 0.89 µs | 0.57 µs | 2.2 KiB | 1.3 KiB |
| `("text123" == "text123") && (7.00000 < 7.00001)` | 47 | 0.95 µs | 0.69 µs | 2.5 KiB | 1.6 KiB |
| `(false \|\| (true == (false \|\| (true == (false \|\| true)))))` | 57 | 2.03 µs | 0.99 µs | 5.2 KiB | 2.8 KiB |
| 100 ids: `-1 == 0 \|\| -1 == 1 \|\| …` | 1,186 | 154.5 µs | 16.9 µs | 301.1 KiB | 45.1 KiB |
| 1,000 ids | 12,886 | 15.8 ms | 169.8 µs | 25.4 MiB | 453.0 KiB |
| 10,000 ids | 138,886 | 1,835.1 ms | 1.73 ms | 2,675.1 MiB | 4.5 MiB |
| 1,000 comparisons: `1 < 2 && 1 < 2 && …` | 8,996 | 10.7 ms | 180.9 µs | 17.9 MiB | 453.1 KiB |
| 10,000 comparisons | 89,996 | 1,221.7 ms | 1.86 ms | 1,723.7 MiB | 4.4 MiB |
| 100 groups: `(0 < 1) && (1 < 2) && …` | 1,278 | 375.6 µs | 50.7 µs | 824.1 KiB | 273.3 KiB |
| 1,000 groups | 14,779 | 34.9 ms | 2.31 ms | 76.4 MiB | 22.6 MiB |
| 1,000 nested brackets: `((( … true … )))` | 2,004 | 2.95 ms | 219.9 µs | 7.1 MiB | 2.1 MiB |
| 1,000 booleans in a chain: `true == true != false == …` | 8,662 | 5.26 ms | 566.2 µs | 8.7 MiB | 8.6 MiB |
| two texts of 1,000 characters | 2,008 | 5.40 µs | 6.64 µs | 8.2 KiB | 8.2 KiB |

- **Short rules** take less time than before: 0.2 to 1 millionth of a second.
- **Long lists** joined by `||` or `&&` now cost time in proportion to their length. In 1.0.4 the time grew with the
  square of the length, and the memory with it (2.6 GiB allocated for 10,000 ids).
- **Bracket groups, nested brackets and chains of `==` and `!=`** still cost time and memory with the square of their
  number: every solved group writes the text anew, and every step of a chain copies the rest of it. A rule with a
  thousand groups takes 2.3 ms; decide what length of rule you accept before it reaches the evaluator.
- **Long quoted text is slower than in 1.0.4** (6.6 µs against 5.4 µs for two texts of 1,000 characters), because the
  text is now read once more to find brackets and operators inside it.

## 6. Threads

`MicroEx.Evaluate` keeps no state between calls. `ThreadTests.cs` evaluates all edge cases on 16 threads at once and
compares with one thread. A longer run of the same kind outside the test project (4 and 16 threads, 15 seconds each,
11.7 and 5.4 million evaluations on .NET 8): 0 outcomes that differ.

`MicroEx.StringComparison` is one value for the process. Two threads that set it differently get each other's setting
in most evaluations. Set it once at start.

## 7. On .NET Framework 4.7.2

Run in a virtual machine (Windows Server 2019, .NET Framework 4.7.2, release 461814) with the library's `net472`
build, the one that goes into the package as `lib/net472`:

- the test project, built as a program for .NET Framework: 65 of 65 tests pass;
- the demo program under German and English culture: output the same, line by line, as with 1.0.4 on that framework;
- all 3,780 edge cases under both cultures and the 24,000 random expressions: the same outcome as on .NET 8 in every
  case. In 221 cases under English and 222 under German culture, and in 3,650 random expressions, the text of a
  runtime message differs ("Input string was not in a correct format." has no input in it on .NET Framework);
- 20,000 terms and 20,000 nested brackets on stacks of 256 KiB and 1 MiB: evaluated.

One test case cannot run there: `"a"u8 == "a"u8` needs a type that .NET Framework does not have, and the test leaves
it out on that runtime.

## 8. Findings

The findings of the test rounds, with their state. "Open" means the behaviour is as described here; the ones a user
is likely to meet are in the readme under "Limits" and "Security notes".

| # | Finding | Example | State |
|---|---|---|---|
| E1 | Numbers are read with the thread's culture | `1.5 < 1.25` is true under a German culture | open |
| E2 | The demo program's expression with a decimal comma passes under every culture, for different reasons | section 1 | open; follows from E1 |
| E3 | Operators or brackets inside quoted text broke the evaluation | `"a(b" == "a(b"` threw | **fixed in 2.0.0** |
| E4 | A readme example stated the wrong result | `false != true && !(-0.2 <= 0.1 \|\| "a" == "b")` is false | fixed in the readme |
| E5 | The readme's error texts were not the ones thrown | | fixed in the readme |
| E6 | Two error texts name the first operand twice | `"bla" == true` → `i1:'"bla"' i2:'"bla"'` | open; kept so that error texts stay the same |
| E7 | Chains of `==` take booleans only | `1 == 1 == true` throws, C# says true | open |
| E8 | A fault behind `\|\|` goes unnoticed when the left side is true | `true \|\|` is true | open |
| E9 | Deep nesting ended the process | 896 levels on a 256 KiB stack | **fixed in 2.0.0** |
| E10 | Long input cost time with the square of its length | section 5 | fixed in 2.0.0 for terms joined by `&&` and `\|\|`; open for chains of `==` and `!=` and for brackets |
| E11 | Four exception types reach the caller | `Exception`, `ArgumentException`, `FormatException`, `OverflowException` | open |
| E12 | A `)` before its `(`, behind a part that can be evaluated, ended the process | `true)(` | **fixed in 2.0.0**: throws |
| E13 | A bracket group inside quoted text was evaluated | `"(true)" == "true"` was true | **fixed in 2.0.0** |
| E14 | Brackets only around parts that are true or false | `(1) == 1` throws | open |
| E15 | Number forms are .NET's, not C#'s | `1,2,3 == 123` is true; `1e3` throws | open |
| E16 | Numbers are `decimal`; C# compares as `double` | `10000000000.00000000000 < 10000000000.00000000001`: true here, false in C# | by design |
| E17 | No operators on text, and no error for them | `"a" + "b" == "ab"` is false | open |
| E18 | `true` and `false` in any letter case | `TRUE` | by design |
| E19 | A leading byte-order mark makes a valid expression fail | U+FEFF in front of `true` | open; see E25 |
| E20 | Long chains ended the process | 284 terms on a 256 KiB stack | **fixed in 2.0.0** |
| E21 | The text comparison setting is global | section 6 | open |
| E22 | No escape for a quote inside text | a text cannot contain `" ==` | open |
| E23 | Text that begins with a combining character was refused, because the quote in front of it was looked for by the rules of the thread's language | `"\u0301a" == "\u0301a"` threw (the text is an accent that stands alone, then `a`) | **fixed in 2.0.0**: decided character by character |
| E24 | A stray word after a text joins it with the next text. 1.0.4 refused such input | `"a" x \|\| "b" == "b"` is false: the text `a" x \|\| "b` is compared with `b` | open; follows from E22 |
| E25 | Characters that language rules skip (soft hyphen, byte-order mark, zero width space) are characters like any other. In 1.0.4 some checks skipped them, and which characters were skipped depended on the runtime; `"a"`, a soft hyphen, `== "a"` gave false | `(\u00ad)`: `Exception` "( expected" in 1.0.4, `ArgumentException` "not recognized as a valid Boolean" now | by design: such input is refused, with the same message on .NET 10 and .NET Framework 4.7.2 |

## How the figures were made

26 December 2026, AMD Ryzen 9 7900. .NET 10 (SDK 10.0.405, runtime 10.0.16) and .NET 8 (SDK 8.0.428, runtime 8.0.34)
on Linux in Microsoft's SDK containers, limited to 4 cores and 6 GiB; .NET Framework 4.7.2 on Windows Server 2019 in a
virtual machine. The tallies in sections 2 to 4 are asserted by the tests, so `dotnet test` repeats them; the time
and memory table in section 5 is the output of the benchmark project, run alone on the machine. The sizes at which 1.0.4 ended the process,
the long thread run and the comparison of the runtimes case by case were made with a measuring program that is not
in this repository.

## What is not tested

- Speed against other libraries.
- Cultures other than German, English and neutral.
- .NET Framework versions other than 4.7.2.
- .NET 10 on Windows: not run here; the CI workflow runs the tests there.

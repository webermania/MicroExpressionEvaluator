# Changelog

What changed in each version, with the input that shows it. Versions follow [semantic versioning](https://semver.org).

## 2.0.0

A major version, because code written against the published packages can notice the difference: much faulty input
is refused with another exception type, some faulty input that had a result is refused, one method of package 1.0.1
is gone, and users of the .NET Framework package change the package and the namespace. "Upgrading from a package on
NuGet" below has the figures.

Rules that were right stay right. An expression that gave the right answer in 1.0.4 gives the same answer, and an
expression without quotes that was refused is refused with the same text (one exception: invisible characters, under
"Changed"). The demo program's 84 expressions have the same outcome as before on .NET 10, .NET 8 and .NET Framework
4.7.2. What differs from 1.0.4 is listed here.

### Fixed: input that ended the host process

In 1.0.4 these did not throw. They overflowed the stack, which a `try`/`catch` cannot stop, so the process that called
`Evaluate` was gone.

| Input | 1.0.4 | 2.0.0 |
|---|---|---|
| `true)(` and other input with a `)` before its `(`, behind a part that can be evaluated | process ends | throws `Invalid input:'true)('! ( expected.` |
| 284 terms joined by `&&` or `\|\|` | process ends | evaluated; tested with 20,000 |
| 896 nested brackets | process ends | evaluated; tested with 20,000 |
| 216 bracket groups in a row | process ends | evaluated; tested with 5,000 |

The sizes are those of .NET 8 on a thread with a 256 KiB stack; with a 1 MiB stack they are about four times as large
(see `TESTING.md`). The 27 inputs of the test rounds that ended the process are kept as a permanent test.

### Fixed: brackets and operators inside quoted text

Text in quotes is now text. In 1.0.4 the evaluator looked for brackets and operators inside it.

| Input | 1.0.4 | 2.0.0 |
|---|---|---|
| `"a(b" == "a(b"` | throws | `True` |
| `"R&D && sales" == "R&D && sales"` | throws | `True` |
| `"<html>" == "<html>"` | throws | `True` |
| `"(true)" == "true"` | `True` (the bracket was evaluated) | `False` |
| `"status (true)" == "status true"` | `True` | `False` |
| `" == "` | `True` (read as two empty texts) | throws: one text is not true or false |

Quoted text starts at a `"` where a value can start and ends at the next `"` that is followed by an operator, a `)`
or the end of the expression. There is still no escape character, so a text cannot contain `" ==` and the like.

Of the 3,780 edge cases in the test data, 57 have a different outcome because of this; all 57 now have the outcome the
C# compiler has for the same text. An expression without quotes cannot be affected.

The price of reading text as text: 1.0.4 cut at every operator and therefore refused some faulty input that is now
read as one text. `"a" x || "b" == "b"` threw; it is now the text `a" x || "b` compared with `b`, and false. In
200,000 random token sequences this happened 30 times (`TESTING.md`, section 4).

### Fixed: text that begins with a combining character

`"\u0301a" == "\u0301a"` (an accent that stands alone, then `a`) threw, because the quotes around a value were looked
for by the rules of the thread's language, and those do not see a quote in front of such a character. Values are now
told apart character by character.

### Changed

- **One package.** `MicroExpressionEvaluator` now holds a build for .NET Framework 4.7.2 and later (`net472`) and one
  for current .NET (`netstandard2.0`). The separate package `MicroExpressionEvaluatorDotNetFramework` is no longer
  needed; see "Upgrading from a package on NuGet" below.
- **Faster on long input.** Terms joined by `&&` and `||` are walked once from left to right. A list of 10,000 ids
  joined by `||` took 1.8 s and allocated 2.6 GiB in 1.0.4; it now takes 1.7 ms and 4.5 MiB. Short rules take less
  time than before (0.59 µs against 0.87 µs for the rule at the top of the readme). Long quoted text is slower
  (6.6 µs against 5.4 µs for two texts of 1,000 characters). All figures: [`TESTING.md`](TESTING.md).
- **Invisible characters are characters.** A soft hyphen, a byte-order mark or a zero width space was skipped by some
  checks of 1.0.4 and not by others, and which ones depended on the runtime. Input that holds one outside of a text
  is refused as before, in some cases with another message: a soft hyphen in brackets, `(\u00ad)`, threw `Exception`
  ("( expected") and now throws `ArgumentException` ("not recognized as a valid Boolean"), on .NET 10 and on .NET
  Framework alike. `"a"`, a soft hyphen, `== "a"` was false and is refused now.
- The demo program targets .NET 10. Its code and its expressions are unchanged.

### Upgrading from a package on NuGet

Checked against the two published packages: their API was compared with this one, and all 3,780 edge cases were run
through each of them and through 2.0.0.

- **From `MicroExpressionEvaluatorDotNetFramework` 1.0.3:** replace the package with `MicroExpressionEvaluator` and
  change `using MicroExpressionEvaluatorDotNetFramework;` to `using MicroExpressionEvaluator;`. `MicroEx.Evaluate`
  and `MicroEx.StringComparison` are the same. That package named MIT as its licence; this one is under Apache-2.0,
  as the repository and package 1.0.1 are.
- **From `MicroExpressionEvaluator` 1.0.1:** update the package. `MicroEx.PopulateExpressionVariable(expression,
  placeHolder, value)`, which left the source in December 2021, is not in this package; write
  `expression.Replace(placeHolder, value)`. It is the only public member that is gone (`dotnet pack` compares the
  package with 1.0.1). The package was built for .NET Core 3.1 and is now built for .NET Standard 2.0, which
  .NET Core 3.1 and everything later can use.
- **Catch `Exception`, not a narrower type.** Much faulty input is refused with another exception type than in the
  published packages, mostly `ArgumentException` where they threw `Exception`.
- Both published packages end the process on `true)(`. That is the first fix in the list above.

| Of the 3,780 edge cases | against 1.0.3 | against 1.0.1 |
|---|---:|---:|
| Same result or same error | 3,155 | 2,415 |
| Refused by both, with another exception type | 524 | 534 |
| Refused by both, same type, another message | 8 | 724 |
| Refused before, a result now (`TRUE` in any letter case, text with brackets or operators, `true \|\|`) | 56 | 55 |
| A result before, refused now (`" == "`; from 1.0.1 also `1 << 1`, `1 ==== 1`, `true &&&& true`) | 2 | 17 |
| Another result (a bracket group inside quoted text) | 8 | 8 |
| Ended the process before | 27 | 27 |

### Added

- A test project (`MicroExpressionEvaluator.Tests`): 65 tests over 3,780 recorded edge cases, 36,000 random expressions
  checked against the C# compiler, and 200,000 random token sequences checked against the 1.0.4 code.
- A benchmark project (`Benchmark`) that measures this version against 1.0.4.
- `TESTING.md`, `SECURITY.md`, this file, and a build on GitHub Actions. A version tag publishes the package on
  nuget.org from there, with symbols and a link to the source of every line.

### Corrected in the readme

- `false != true && !(-0.2 <= 0.1 || "a" == "b")` is `False`. The readme said `True`.
- The error texts shown are now the ones the library throws.
- The speed comparisons ("100x", "1000x") are gone: no measurement in this repository supports them.

## 1.0.4

The code in this repository until 2.0.0 (assembly version 1.0.4.0). It was not published as a package of its own.
Packages from that time on NuGet: `MicroExpressionEvaluator` 1.0.1 (September 2021, for .NET Core 3.1) and
`MicroExpressionEvaluatorDotNetFramework` 1.0.3 (December 2022, namespace `MicroExpressionEvaluatorDotNetFramework`).

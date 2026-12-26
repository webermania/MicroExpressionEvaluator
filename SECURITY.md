# Security

## Reporting a vulnerability

Please report it privately: on the repository's **Security** tab choose **Report a vulnerability**. Do not open a public
issue for it. You get an answer within a week; a fix and a new version follow as fast as the fault allows, and the
changelog names what was wrong.

A report is most useful with the expression, the .NET version, the culture of the thread and what happened.

## What counts

The library takes text from people and answers true or false. These are vulnerabilities:

- an expression that ends the process or does not return (1.0.4 had such input, see the [changelog](CHANGELOG.md));
- an expression that does anything other than compare the values written in it;
- a short expression that takes time or memory out of proportion to its length.

These are not, because the library cannot know where your text comes from:

- a rule that changes its meaning because you inserted a value from a visitor into it (see "Security notes" in the
  readme);
- a very long rule that takes long. Limit the length you accept; `TESTING.md` has the figures.

## Supported versions

The latest release gets fixes.

# Lumberjack4.StyleCop.Analyzers

House-style rules for C# that neither the `.editorconfig` nor [StyleCop.Analyzers](https://github.com/DotNetAnalyzers/StyleCopAnalyzers)
can express, plus a pre-commit hook that applies every fix automatically. Each rule is an ordinary Roslyn analyzer:
its warnings show in Visual Studio as you type (with a light-bulb fix where one exists), in `dotnet build`, and, with
warnings as errors in Release, they fail CI.

## Rules

| ID | Category | Rule | Fix | Setting |
|---|---|---|---|---|
| [LSA1000](docs/rules/LSA1000.md) | Spacing | No space after a spread's `..`: `[..cards]`, not `[.. cards]` | Yes | |
| [LSA1001](docs/rules/LSA1001.md) | Spacing | `=` and `=>` line up on consecutive lines | Yes | |
| [LSA1100](docs/rules/LSA1100.md) | Readability | `#endregion` repeats its region's label | Yes | |
| [LSA1101](docs/rules/LSA1101.md) | Readability | An empty property pattern says it's a null check: `{ /* not null */ } name`, `not null` or `null` | Yes | |
| [LSA1400](docs/rules/LSA1400.md) | Maintainability | The byte order mark matches `charset` (not checked in Visual Studio) | Yes | `charset` (`utf-8-bom`) |
| [LSA1401](docs/rules/LSA1401.md) | Maintainability | Line endings match `end_of_line` | Yes | `end_of_line` (`crlf`) |
| [LSA1500](docs/rules/LSA1500.md) | Layout | A single-statement body goes on its condition's line: `if (x is null) { return; }` | Yes | `max_line_length` |
| [LSA1501](docs/rules/LSA1501.md) | Layout | Lines of code fit within `max_line_length` | No | `max_line_length` (180) |
| [LSA1502](docs/rules/LSA1502.md) | Layout | A blank line separates the `const`, `static` and instance field groups | Yes | |
| [LSA1600](docs/rules/LSA1600.md) | Documentation | `///` lines fit within `lsa_doc_comment_max_line_length` | No | `lsa_doc_comment_max_line_length` (120) |
| [LSA1601](docs/rules/LSA1601.md) | Documentation | One space, not two, after a sentence's end in comments and documentation | Yes | |
| [LSA1602](docs/rules/LSA1602.md) | Documentation | Top-level `///` tag content goes on its own lines, or inline next to the tags | Yes | `lsa_doc_comment_tag_layout` (`multiline`), `lsa_doc_comment_inline_tags`, `lsa_doc_comment_multiline_tags` |

IDs follow StyleCop's category blocks, so `LSA1500` sits with StyleCop's `SA1500` layout rules: LSA1000s Spacing,
LSA1100s Readability, LSA1200s Ordering, LSA1300s Naming, LSA1400s Maintainability, LSA1500s Layout and LSA1600s
Documentation.

Every rule is a warning by default. Settings are read from the project's `.editorconfig`; the values in brackets are
used when a setting is missing. Turn a rule down or off like any other:

```ini
[*.cs]
max_line_length = 180
lsa_doc_comment_max_line_length = 120
lsa_doc_comment_tag_layout = multiline
dotnet_diagnostic.LSA1500.severity = none
```

## Using it in a project

The package is on [nuget.org](https://www.nuget.org/packages/Lumberjack4.StyleCop.Analyzers). Reference it from
`Directory.Build.props`, next to StyleCop:

```xml
<PackageReference Include="Lumberjack4.StyleCop.Analyzers" Version="0.1.0-beta.2" PrivateAssets="all" />
```

## The pre-commit hook

[`hooks/pre-commit`](hooks/pre-commit) fixes the house style in the C# files you're committing, then builds the
solution in Release. It runs `dotnet format style` and `dotnet format analyzers`, which apply the fixes for the
`.editorconfig` rules, StyleCop and these rules. It never runs `dotnet format whitespace`, because that undoes LSA1001's
alignment.

Only rules at warning or error severity are fixed, including each analyzer's defaults; a rule set to `suggestion` or
`none` in the `.editorconfig` is left alone. A warning the hook can't fix (a long line, a missing doc comment) stops
the commit only if the Release build treats warnings as errors:

```xml
<TreatWarningsAsErrors Condition="'$(Configuration)' == 'Release'">true</TreatWarningsAsErrors>
```

Without it, the commit goes through and the warning stays in the build output.

Install it once per clone of a consuming repository:

```bash
mkdir -p .githooks
cp path/to/hooks/pre-commit .githooks/pre-commit   # the package also carries it, under hooks/
git config core.hooksPath .githooks
```

Commit `.githooks/pre-commit` so everyone gets the same hook, and mark it `text eol=lf` in `.gitattributes`. A file
with unstaged changes as well as staged ones stops the commit rather than having its unstaged lines committed. Skip
the hook for one commit with `git commit --no-verify`. It takes about 20 to 30 seconds, most of it loading the
solution.

## Building

```bash
dotnet build Lumberjack4.StyleCop.Analyzers.slnx
dotnet test Lumberjack4.StyleCop.Analyzers.slnx
dotnet pack src/Lumberjack4.StyleCop.Analyzers.Package -c Release -o artifacts
```

The analyzers target `netstandard2.0` and Roslyn 4.14, so any .NET 9 or later SDK, and Visual Studio 2022 17.14 or
later, can load them.

## Trying unreleased changes in another repository

[`scripts/pack-local.ps1`](scripts/pack-local.ps1) packs the current code as a pre-release version such as
`0.1.0-dev.3` into a local folder, so another repository can use it without a release. Nothing is published
and no version in this repository changes. Each run gets the next `dev` number, because NuGet caches a package by its
version forever.

The folder is named by the `LOCAL_PACKAGES_PATH` environment variable, which keeps each machine's paths out of the
repository. Set it once, as a user environment variable, then open a new terminal (or pass `-Output` to the script).

```powershell
./scripts/pack-local.ps1                     # 0.1.0-dev.N now; after 0.1.0 ships, 0.1.1-dev.N
./scripts/pack-local.ps1 -BaseVersion 0.2.0  # dev builds of a release that adds rules
```

In the other repository:

1. Add the folder as a package source, once per machine. It's a user-level setting, so no repository changes:
   `dotnet nuget add source $env:LOCAL_PACKAGES_PATH --name local-packages`.
2. Change the package reference to the printed version, or float to the newest dev build: `Version="0.1.0-dev.*"`.
   Put the release version back before committing.
3. Restart Visual Studio, which keeps analyzers loaded until it closes.

## Releasing

1. Move the new rules from `AnalyzerReleases.Unshipped.md` to `AnalyzerReleases.Shipped.md` under a `## Release x.y.z`
   heading. The heading takes no pre-release label (the build rejects one), so `0.2.0-beta.1` ships under
   `## Release 0.2.0`. A release that adds rules always bumps the minor version, so headings never repeat.
2. Set `<Version>` in `Directory.Build.props`.
3. Tag the commit `vx.y.z` and push the tag. CI builds, tests, packs and publishes to nuget.org.

Publishing uses nuget.org trusted publishing, so no API key is stored. It needs, once: a trusted publishing policy on
nuget.org for this repository and `ci.yml`, and the repository secret `NUGET_USER` set to the nuget.org user name.

A rule's ID never changes and a retired ID is never reused: other repositories' `.editorconfig` files refer to them.

## License

[MIT](LICENSE).

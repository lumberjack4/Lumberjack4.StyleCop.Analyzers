# CLAUDE.md

House-style Roslyn analyzers and code fixes for C#, published to nuget.org as Lumberjack4.StyleCop.Analyzers, plus the
pre-commit hook consuming repositories install. [README.md](README.md) covers the rules, settings and releasing.

## Rules

- **Never commit, push, tag or publish without explicit approval** in the current conversation. A `vX.Y.Z` tag
  publishes to nuget.org, where a version can never be deleted or reused.
- **Ask before building a new rule or setting**: it changes every consuming repository.
- **Rule IDs are permanent**: never renumber a rule or reuse a retired ID. A new rule needs a row in
  `AnalyzerReleases.Unshipped.md` (the build checks), a page in `docs/rules/`, a row in the README's table, and tests
  for what it reports, what it leaves alone, and its fix.
- **Names use the prefix `Lumberjack4`**, never the owner's real name.
- **Follow [style.md](style.md)**, the `.editorconfig` and `stylecop.json`. Release builds treat warnings as errors.

## Build, test, pack

```bash
dotnet build Lumberjack4.StyleCop.Analyzers.slnx
dotnet test Lumberjack4.StyleCop.Analyzers.slnx
dotnet pack src/Lumberjack4.StyleCop.Analyzers.Package -c Release -o artifacts
```

The analyzers target `netstandard2.0` and Roslyn 4.14. Code fixes are a separate assembly because the compiler can't
load Workspaces. Tests download .NET 8 reference assemblies on first run.

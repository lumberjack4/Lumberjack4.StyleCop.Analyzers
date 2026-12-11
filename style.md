# style.md

Coding style for this repository, used together with the `.editorconfig`.

Most rules below are enforced as **build warnings**, so `dotnet build` shows any slips. Three sources raise them: the
`.editorconfig` (`EnforceCodeStyleInBuild`), StyleCop.Analyzers (configured in `stylecop.json`), and
Lumberjack4.StyleCop.Analyzers, the house rules neither of the others can express (`LSA1000` and up). The StyleCop rules
that contradict this guide are turned off at the end of the `.editorconfig`, each with its reason. The pre-commit hook
applies every automatic fix before each commit.

This is a living document: when a rule turns out wrong, change it here first, then the code.

## Files

- UTF-8 **without a BOM**, CRLF line endings, 4-space indent, final newline. Exceptions: YAML (2-space indent), and
  shell scripts and the git hooks (LF: a CR breaks the shebang line).
- PowerShell scripts run under PowerShell 7 (`pwsh`), which reads UTF-8 without a BOM. Windows PowerShell 5.1 would
  misread their non-ASCII text.
- **One type per file**, file name = type name. Folder = namespace (`dotnet_style_namespace_match_folder`).
- File-scoped namespaces (`namespace Lumberjack4.StyleCop.Analyzers;`).
- Maximum line length 180 characters. Don't break a line that fits: a declaration stays on one line with its base type
  (`public sealed class LineLengthAnalyzer : DiagnosticAnalyzer`) unless that passes 180. Two exceptions always get
  their own line: a constructor's `: base(...)` or `: this(...)` call, and a generic `where` constraint.
- XML doc comments and `//` comments wrap at 120 characters; code wraps at 180.

## Usings

- No implicit usings: every file lists its own `using` directives. Never enable `<ImplicitUsings>`.
- `System.*` first, then the rest, alphabetically. Usings go outside the namespace.
- Use the PascalCase BCL type name for **member access**: `String.Empty`, `String.IsNullOrEmpty`, `UInt64.MaxValue`,
  `Int32.Parse`. Use the keyword for declarations: `string name`, `int count`.

## Naming

- Types, methods, properties, events, constants, enum members: `PascalCase`.
- Private instance fields: `_camelCase` (underscore prefix).
- Private `static` and `const` fields: `PascalCase`, with no underscore. The `.editorconfig` naming rules check all of
  these in the build (IDE1006).
- Local variables and parameters: `camelCase`. Local constants: `PascalCase`.
- Interfaces start with `I`.
- Async methods end in `Async`.
- Write names out in full: `descriptor`, not `desc`; `position`, not `pos`. Abbreviate only when it's absolutely
  necessary. The exceptions:
  - `Info` is fine (`SymbolInfo`, `TypeInfo`).
  - A single-letter lambda parameter or loop counter is fine when the context makes clear what it refers to
    (`items.Max(item => item.Column)`, `for (var i = 0; i < text.Length; i++)`).
  - Code that follows a published algorithm or format keeps the source's names, so it can be checked against it (the
    `.editorconfig` keys keep their published names, such as `max_line_length` and `end_of_line`).
- Tests: `Subject_ExpectedBehaviour`, e.g. `LineComment_TwoSpaces_BecomeOne`.

## No `this.` qualification

Never write `this.`: the `_` prefix already marks fields, and everything else reads fine unqualified. The build warns
on `this.` (editorconfig `dotnet_style_qualification_for_* = false:warning`).

```csharp
var settings = options.AnalyzerConfigOptionsProvider.GetOptions(tree);
context.ReportDiagnostic(Diagnostic.Create(descriptor, location));
```

## Nullable reference types

On for the whole repo, and nullable warnings fail the build. Mark a reference type `?` only when `null` has a meaning
(say what it means in the XML docs); otherwise initialise it (`= String.Empty;`, `= [];`, `= new();`).

## Null checks

Always `is null` / `is not null`, never `== null` / `!= null`.

## Var

Use `var` for locals whenever the type is clear from the right-hand side or doesn't matter.

## Collection expressions

No space after a spread's `..`: write `[..items]`, not `[.. items]`. The `.editorconfig` can't express this, and Visual
Studio's formatter puts the space back (Format Document, Code Cleanup, and formatting as you type `;`).

## Enums

Give every member an explicit number, counting up in declaration order (`None = 0,`), so `Enum.GetValues` and the
declaration agree. A setting or a serialized value can hold the numbers, so a member's number never changes once it's in
use: add a new member at the end with the next number, and never reuse a removed member's number. Pin each enum's
numbers in a test, so a change fails the tests.

## Braces and single-line statements

Allman braces (opening brace on its own line). Always use braces, even for one statement. A single-statement body
goes on the same line as its condition, inside the braces:

```csharp
// Correct
if (value is null) { return defaultValue; }
foreach (var line in text.Lines) { Check(line); }

// Wrong: missing braces
if (value is null)
    return defaultValue;

// Wrong: braces present but body on the next line
if (value is null)
{
    return defaultValue;
}
```

Bodies longer than one statement use normal Allman blocks. A `try`/`catch` whose blocks are each one statement may sit
on aligned single lines:

```csharp
try                              { return StrictUtf8.GetString(bytes); }
catch (DecoderFallbackException) { return null;                         }
```

A closing brace is followed by a blank line before the next statement (not before another `}`, `else`, `catch` or
`finally`). A comment is never followed by a blank line: it sits directly on the code it describes.

## Class layout

Order members by access, then by kind. Each group sits in a `#region` whose label is repeated on `#endregion`:

1. **Public**: fields, then events, properties, methods
2. **Internal**: fields, events, properties, methods
3. **Constructors**
4. **Protected**: events, properties, methods (no protected fields: use protected properties)
5. **Private**: events, properties, methods, then **fields last**
6. Explicit interface implementations or a base-class override group may get their own region, e.g.
   `#region IDisposable Implementation`.

Within a group, `static` members come before instance members. Within a fields region: `const`, `static readonly`,
`static`, `readonly`, then instance fields.

```csharp
#region Public Properties
// ...
#endregion Public Properties

#region Constructors
// ...
#endregion Constructors

#region Private Fields
// ...
#endregion Private Fields
```

Region labels: `Public Fields`, `Public Properties`, `Public Methods`, `Internal …`, `Constructors`, `Protected …`,
`Private Methods`, `Private Fields`. Interfaces use `Properties` and `Methods`.

## Constructors

An empty constructor body is an inline comment, not an empty block:

```csharp
public InvalidSettingException(string message)
    : base(message)
{ /* Nothing to do */ }
```

## Methods and local functions

- Keep parameter lists to 4 or fewer; group related values into a record when a list grows.
- Use local functions for small, method-private logic; prefer `static` local functions. Precede each one with a line
  of `/` characters out to column 80 (no XML docs on local functions).
- **`=>` always wins:** any method, constructor, property, accessor or local function whose body is a single
  expression uses an expression body, as long as it fits on one line (the build warns otherwise). A single expression
  that naturally spans lines (such as an object initializer or a conditional) may also use `=>`.
- Don't keep a block body just to hold a comment. Fold the explanation into the `<summary>`; pending work becomes a
  `// TODO: …` line directly above the doc comment.
- If the parameters or arguments don't fit on one line, put the first on the declaration's line and each of the rest
  on its own line, aligned to the first:

```csharp
public void MyMethod(string firstParam,
                     string secondParam,
                     string thirdParam)
```

## Method chaining

When a chain spans lines, keep the first call on the object's line and align every following `.` under the first one:

```csharp
var labels = directives.Where(directive => directive.IsKind(SyntaxKind.EndRegionDirectiveTrivia))
                      .Select(directive => directive.ToString())
                      .ToList();
```

## Alignment

On consecutive lines, align `=` (assignments, compound assignments, object initializers) and `=>` (switch arms) to
the rightmost one. Within one object initializer, align every member, even across blank lines and comments:

```csharp
var length     = line.Span.Length;
var isDoc      = IsDocCommentLine(text, line);
var limit      = isDoc ? docLimit : codeLimit;
var descriptor = isDoc ? Descriptors.DocCommentLineLength : Descriptors.LineLength;

return setting switch
{
    "crlf" => "\r\n",
    "lf"   => "\n",
    "cr"   => "\r",
    _      => null,
};
```

## Entry points

Every `Program.cs` defines a `Program` class with a `Main` method. No top-level statements. Break startup into
private static helper methods.

## XML documentation

Every type and every member except private fields gets XML docs, tests included. The build generates the
documentation file, so a missing doc is a warning.

- Every tag's content goes on its own line, never inline:

```csharp
/// <summary>
/// Gets a setting for a file, lower-cased and trimmed.
/// </summary>
/// <param name="key">
/// The setting's key.
/// </param>
```

- A `bool` property's summary starts "Gets or sets a value indicating whether …" (or "Gets a value indicating
  whether …" when it has no setter).
- Wrap `true`, `false` and `null` as `<see langword="null"/>`.
- Say what `null` means wherever a value can be `null`.
- **Type summaries are descriptive.** A class, record, interface or struct summary explains what the type does and what
  it's for: who uses it, and where it fits in the analyzers. Usually two to four sentences. A reader should understand
  the type's role without opening the file.
- **Member summaries are short**, with any needed "why" folded in. Name the rule (`LSA1601`) for anything that
  implements one; its page in `docs/rules/` explains it.
- **Document what the code is and does now, nothing else.** Docs and comments say what a thing is responsible for, what
  it does, and the compiler or editor behaviour behind it. They never mention:
  - **how the code came to be:** decisions, who decided, dates, conversations or reviews ("decided", "the owner chose",
    "agreed 2026-12-12");
  - **history:** what it used to do or how it changed ("no longer", "now", "instead of", "was");
  - **plans:** "for now", "until then", "later", "will be able to". Planned work goes on a `TODO` line, never in a
    doc;
  - **flow jargon in place of a description:** "the follow-up step after …". Say what the thing does: "Reports the part
    of a line past the limit."

  The history belongs in the commit messages.

```csharp
// Wrong: history and plans
/// Falls back to 180 for now; this used to be hard-coded until projects asked for their own limit.

// Right: what it is and does
/// The house style's longest line of code, used when max_line_length isn't set.
```

- **Enums use fixed wording.** The type's summary starts "Defines the …"; each member's starts "Specifies …":

```csharp
/// <summary>
/// Defines the line endings a file can use.
/// </summary>
public enum LineEnding
{
    /// <summary>
    /// Specifies Windows line endings (CR LF).
    /// </summary>
    CrLf = 0,
```

- **`<remarks>` is rare.** Use it only for exceptional information a reader would otherwise miss and that would lead
  them to misuse or break the code, e.g. "Visual Studio calls this on a background thread; never touch the editor from
  it", or "public only so the test project can call it". Not for TODOs, status notes, repeated boilerplate, or anything
  the summary can say in a sentence.
- Positional records document their parameters with `<param>` tags on the record.

## Sentence spacing

In comments and documentation, put one space after a sentence's `.`, `?` or `!`, never two. LSA1601 checks this; it
skips code inside comments (`?.`, `!.`, operators, `<c>`, `<code>` and backtick spans).

## Inline comments

Comment generously inside real logic. The goal is that someone new to the code can follow every method by reading the
comments alone.

- **Simple members need no inline comments.** Auto-properties, simple getters/setters, one-line `=>` members and plain
  data records are covered by their XML docs. Anything extra about them goes in the `<summary>`, not a `//` line.
- Comment the **why** and the compiler or editor behaviour behind the code, not a restatement of the syntax (e.g.
  `// "off" is the value .editorconfig uses to switch max_line_length off.`).
- Before each logical step in a method, say what it does in plain words.
- `TODO: …` marks planned work. For a member with no body to hold it, put the TODO line directly above
  the member's doc comment.

## Tests

- xUnit v3, run by Microsoft.Testing.Platform (`global.json` opts the repo in). One test class per class under test,
  in a folder mirroring the source project (`tests/Lumberjack4.StyleCop.Analyzers.Tests/`).
- `[Fact]` for a single case; `[Theory]` with `[InlineData]` for tables of cases. Comment any non-obvious expected
  value.
- Prefer the specific assertion: `Assert.Single(items, predicate)` over counting, `Assert.Equal(expected, sequence)` for
  sequences, `Assert.Throws<T>` (exact type) for exceptions. xUnit assertions take no message argument, so name the test
  and comment the case instead.
- Tests are documented like everything else.

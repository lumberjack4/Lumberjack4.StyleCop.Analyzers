using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Builds and runs the rule tests. Each test compiles a small source file against .NET 8's reference assemblies, checks
/// the diagnostics against the <c>[| |]</c> markup (or an explicit list), then applies the code fix one diagnostic at a
/// time and with Fix All, and checks the result.
/// </summary>
internal static class RuleTest
{
    #region Internal Methods

    /// <summary>
    /// Checks a rule's diagnostics and its fix.
    /// </summary>
    /// <typeparam name="TAnalyzer">
    /// The analyzer under test.
    /// </typeparam>
    /// <typeparam name="TCodeFix">
    /// Its code fix, or <see cref="EmptyCodeFixProvider"/> for a rule with none.
    /// </typeparam>
    /// <param name="source">
    /// The source, with each expected diagnostic marked <c>[|like this|]</c>.
    /// </param>
    /// <param name="fixedSource">
    /// The source once every diagnostic is fixed; the same as <paramref name="source"/> when nothing should change.
    /// </param>
    /// <param name="editorConfig">
    /// Lines for the <c>[*.cs]</c> section of an .editorconfig, or <see langword="null"/> for none.
    /// </param>
    /// <returns>
    /// A task that fails if the diagnostics or the fixed source differ from what's expected.
    /// </returns>
    internal static Task VerifyAsync<TAnalyzer, TCodeFix>(string source, string fixedSource, string? editorConfig = null)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        var test       = Create<TAnalyzer, TCodeFix>(editorConfig);
        test.TestCode  = source;
        test.FixedCode = fixedSource;

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Creates a test with no sources yet, for tests that need exact control over the text, its encoding or the
    /// expected diagnostics.
    /// </summary>
    /// <typeparam name="TAnalyzer">
    /// The analyzer under test.
    /// </typeparam>
    /// <typeparam name="TCodeFix">
    /// Its code fix, or <see cref="EmptyCodeFixProvider"/> for a rule with none.
    /// </typeparam>
    /// <param name="editorConfig">
    /// Lines for the <c>[*.cs]</c> section of an .editorconfig, or <see langword="null"/> for none.
    /// </param>
    /// <param name="wholeFile">
    /// Whether the rule judges the whole file (its length, encoding or line endings). The testing library normally
    /// re-runs each test with a <c>#pragma warning disable</c> line added at the top, to prove the rule can be
    /// suppressed; for a whole-file rule that extra line changes the very thing being checked, so the check is skipped.
    /// </param>
    /// <returns>
    /// The test, ready for sources and expectations.
    /// </returns>
    internal static CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> Create<TAnalyzer, TCodeFix>(string? editorConfig = null, bool wholeFile = false)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        var test = new CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> { ReferenceAssemblies = ReferenceAssemblies.Net.Net80 };
        if (editorConfig is not null) { test.TestState.AnalyzerConfigFiles.Add(("/.editorconfig", $"root = true\r\n\r\n[*.cs]\r\n{editorConfig}\r\n")); }

        if (wholeFile) { test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck; }

        return test;
    }

    /// <summary>
    /// Creates a source file's text with an exact encoding.
    /// </summary>
    /// <param name="text">
    /// The file's contents.
    /// </param>
    /// <param name="byteOrderMark">
    /// Whether the file is UTF-8 with a byte order mark.
    /// </param>
    /// <returns>
    /// The text.
    /// </returns>
    internal static SourceText Text(string text, bool byteOrderMark = true) => SourceText.From(text, new UTF8Encoding(byteOrderMark));

    /// <summary>
    /// Creates an expected diagnostic.
    /// </summary>
    /// <param name="id">
    /// The rule's ID.
    /// </param>
    /// <returns>
    /// The diagnostic, to be given a span and arguments.
    /// </returns>
    internal static DiagnosticResult Diagnostic(string id) => new(id, DiagnosticSeverity.Warning);

    #endregion Internal Methods
}

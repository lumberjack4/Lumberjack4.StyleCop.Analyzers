using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1401 and its fix: every line ends with <c>end_of_line</c>.
/// </summary>
public sealed class LineEndingsTests
{
    #region Public Methods

    /// <summary>
    /// With no setting, LF line endings are reported once, on the first line, and all become CRLF.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task LineFeeds_DefaultSetting_AreFixed()
    {
        var test = RuleTest.Create<LineEndingsAnalyzer, LineEndingsCodeFixProvider>(wholeFile: true);
        test.TestState.Sources.Add((Path, RuleTest.Text("class C\n{\n}\n")));
        test.TestState.ExpectedDiagnostics.Add(RuleTest.Diagnostic(DiagnosticIds.LineEndings).WithSpan(Path, 1, 1, 1, 8).WithArguments("3", "CRLF", "crlf"));
        test.FixedState.Sources.Add((Path, RuleTest.Text("class C\r\n{\r\n}\r\n")));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// In a mostly correct file, the report points at the first wrong line and counts only the wrong ones.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task MixedLineEndings_FirstWrongLineIsReported()
    {
        var test = RuleTest.Create<LineEndingsAnalyzer, LineEndingsCodeFixProvider>(wholeFile: true);
        test.TestState.Sources.Add((Path, RuleTest.Text("class C\r\n{\n}\r\n")));
        test.TestState.ExpectedDiagnostics.Add(RuleTest.Diagnostic(DiagnosticIds.LineEndings).WithSpan(Path, 2, 1, 2, 2).WithArguments("1", "CRLF", "crlf"));
        test.FixedState.Sources.Add((Path, RuleTest.Text("class C\r\n{\r\n}\r\n")));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// With <c>end_of_line = lf</c>, CRLF line endings are the wrong ones.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task CarriageReturns_LfSetting_AreFixed()
    {
        var test = RuleTest.Create<LineEndingsAnalyzer, LineEndingsCodeFixProvider>("end_of_line = lf", wholeFile: true);
        test.TestState.Sources.Add((Path, RuleTest.Text("class C\r\n{\r\n}\r\n")));
        test.TestState.ExpectedDiagnostics.Add(RuleTest.Diagnostic(DiagnosticIds.LineEndings).WithSpan(Path, 1, 1, 1, 8).WithArguments("3", "LF", "lf"));
        test.FixedState.Sources.Add((Path, RuleTest.Text("class C\n{\n}\n")));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// A file that already uses CRLF throughout is accepted.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ConsistentCrLf_IsAccepted()
    {
        var test = RuleTest.Create<LineEndingsAnalyzer, LineEndingsCodeFixProvider>(wholeFile: true);
        test.TestState.Sources.Add((Path, RuleTest.Text("class C\r\n{\r\n}\r\n")));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    #endregion Public Methods

    #region Private Fields

    private const string Path = "/0/Test0.cs";

    #endregion Private Fields
}

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1501 (lines of code) and LSA1600 (documentation comment lines), which have no automatic fix.
/// </summary>
public sealed class LineLengthTests
{
    #region Public Methods

    /// <summary>
    /// A line of code past <c>max_line_length</c> is reported from the first character past the limit.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task CodeLine_PastLimit_IsReported()
    {
        // Line 3 is 27 characters; with a limit of 20 the squiggle covers columns 21 to 27.
        var test      = RuleTest.Create<LineLengthAnalyzer, EmptyCodeFixProvider>("max_line_length = 20", wholeFile: true);
        test.TestCode = "class C\r\n{\r\n    int Value = 1000000000;\r\n}\r\n";
        test.ExpectedDiagnostics.Add(RuleTest.Diagnostic(DiagnosticIds.LineLength).WithSpan(3, 21, 3, 28).WithArguments("27", "20"));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// A documentation comment line has its own, shorter limit, and code lines aren't held to it.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task DocCommentLine_PastDocLimit_IsReported()
    {
        // Line 4 is 38 characters; the code limit stays at its default of 180.
        var test      = RuleTest.Create<LineLengthAnalyzer, EmptyCodeFixProvider>("lsa_doc_comment_max_line_length = 20", wholeFile: true);
        test.TestCode = "class C\r\n{\r\n    /// <summary>\r\n    /// Gets the answer to everything.\r\n    /// </summary>\r\n    int Value = 42;\r\n}\r\n";
        test.ExpectedDiagnostics.Add(RuleTest.Diagnostic(DiagnosticIds.DocCommentLineLength).WithSpan(4, 21, 4, 39).WithArguments("38", "20"));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// With no setting, the limit is the house style's 180 characters.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NoSetting_UsesDefaultLimit()
    {
        // `class C { string S = "` and `"; }` take 26 characters, so 155 x's make a line of 181.
        var test      = RuleTest.Create<LineLengthAnalyzer, EmptyCodeFixProvider>(wholeFile: true);
        test.TestCode = "class C { string S = \"" + new string('x', 155) + "\"; }\r\n";
        test.ExpectedDiagnostics.Add(RuleTest.Diagnostic(DiagnosticIds.LineLength).WithSpan(1, 181, 1, 182).WithArguments("181", "180"));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// <c>max_line_length = off</c> turns the check off.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task SettingOff_DisablesCheck()
    {
        var test      = RuleTest.Create<LineLengthAnalyzer, EmptyCodeFixProvider>("max_line_length = off", wholeFile: true);
        test.TestCode = "class C { string S = \"" + new string('x', 300) + "\"; }\r\n";

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    #endregion Public Methods
}

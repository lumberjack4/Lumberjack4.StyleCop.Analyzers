using System.Threading.Tasks;
using Lumberjack4.StyleCop.Analyzers.CodeFixes;
using Xunit;

namespace Lumberjack4.StyleCop.Analyzers.Tests;

/// <summary>
/// Tests LSA1400 and its fix: a file's byte order mark matches <c>charset</c>.
/// </summary>
public sealed class FileEncodingTests
{
    #region Public Methods

    /// <summary>
    /// With no setting, a file without a byte order mark is reported and given one.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NoByteOrderMark_DefaultCharset_IsFixed()
    {
        var test = RuleTest.Create<FileEncodingAnalyzer, FileEncodingCodeFixProvider>(wholeFile: true);
        test.TestState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: false)));
        var expected = RuleTest.Diagnostic(DiagnosticIds.FileEncoding).WithSpan(Path, 1, 1, 1, 1).WithArguments("UTF-8 with a byte order mark", "utf-8-bom");
        test.TestState.ExpectedDiagnostics.Add(expected);
        test.FixedState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: true)));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// With <c>charset = utf-8</c>, a byte order mark is reported and removed.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ByteOrderMark_Utf8Charset_IsRemoved()
    {
        var test = RuleTest.Create<FileEncodingAnalyzer, FileEncodingCodeFixProvider>("charset = utf-8", wholeFile: true);
        test.TestState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: true)));
        var expected = RuleTest.Diagnostic(DiagnosticIds.FileEncoding).WithSpan(Path, 1, 1, 1, 1).WithArguments("UTF-8 without a byte order mark", "utf-8");
        test.TestState.ExpectedDiagnostics.Add(expected);
        test.FixedState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: false)));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// A file with a byte order mark meets the default setting.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task ByteOrderMark_DefaultCharset_IsAccepted()
    {
        var test = RuleTest.Create<FileEncodingAnalyzer, FileEncodingCodeFixProvider>(wholeFile: true);
        test.TestState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: true)));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Inside Visual Studio the rule is skipped, so a file without a byte order mark isn't reported.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NoByteOrderMark_InsideVisualStudio_IsSkipped()
    {
        var test = RuleTest.Create<FileEncodingAnalyzer, FileEncodingCodeFixProvider>(wholeFile: true);
        test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", "is_global = true\r\nbuild_property.BuildingInsideVisualStudio = true\r\n"));
        test.TestState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: false)));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// When the property is <c>false</c>, as it is outside Visual Studio, the rule still reports.
    /// </summary>
    /// <returns>
    /// A task that completes when the test has run.
    /// </returns>
    [Fact]
    public Task NoByteOrderMark_OutsideVisualStudio_IsReported()
    {
        var test = RuleTest.Create<FileEncodingAnalyzer, FileEncodingCodeFixProvider>(wholeFile: true);
        test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", "is_global = true\r\nbuild_property.BuildingInsideVisualStudio = false\r\n"));
        test.TestState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: false)));
        var expected = RuleTest.Diagnostic(DiagnosticIds.FileEncoding).WithSpan(Path, 1, 1, 1, 1).WithArguments("UTF-8 with a byte order mark", "utf-8-bom");
        test.TestState.ExpectedDiagnostics.Add(expected);
        test.FixedState.Sources.Add((Path, RuleTest.Text(Code, byteOrderMark: true)));

        return test.RunAsync(TestContext.Current.CancellationToken);
    }

    #endregion Public Methods

    #region Private Fields

    private const string Path = "/0/Test0.cs";
    private const string Code = "class C\r\n{\r\n}\r\n";

    #endregion Private Fields
}

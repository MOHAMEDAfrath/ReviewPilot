using Microsoft.Extensions.Logging.Abstractions;
using ReviewPilot.Api.Analysis;
using ReviewPilot.Eval;

namespace ReviewPilot.Tests;

/// <summary>
/// Checks the evaluation cases themselves, without Gemini: if a case expects the wrong
/// line, every eval score built on it would be wrong too.
/// </summary>
public class EvalCasesTests
{
    private static readonly RoslynReviewer Roslyn = RoslynReviewer.CreateDefault(NullLogger<RoslynReviewer>.Instance);

    public static TheoryData<string> CaseNames() => [.. EvalCase.LoadAll().Select(c => c.Name)];

    [Theory]
    [MemberData(nameof(CaseNames))]
    public async Task Roslyn_finds_exactly_what_the_case_expects(string name)
    {
        var evalCase = EvalCase.LoadAll().Single(c => c.Name == name);

        var findings = await Roslyn.AnalyzeAsync([evalCase.ToSourceFile()]);

        Assert.Equal(
            evalCase.Expected.OrderBy(e => e.Line).ThenBy(e => e.RuleId),
            findings.Select(f => new ExpectedFinding(f.RuleId, f.Line)).OrderBy(e => e.Line).ThenBy(e => e.RuleId));
    }

    [Theory]
    [InlineData("CA1854")] // Mohamed's case
    [InlineData("CA2017")] // Mohamed's case
    [InlineData("RP0001")]
    [InlineData("CA2200")]
    public void There_is_a_case_for_the_rule(string ruleId)
    {
        Assert.Contains(EvalCase.LoadAll(), c => c.Expected.Any(e => e.RuleId == ruleId));
    }

    [Fact]
    public void A_case_becomes_a_new_file_where_every_line_is_changed()
    {
        var evalCase = new EvalCase("demo", "Demo", "class A\n{\n}", []);

        Assert.Equal("@@ -0,0 +1,3 @@\n+class A\n+{\n+}", evalCase.Patch);
        Assert.Equal(new[] { 1, 2, 3 }, evalCase.ToSourceFile().ChangedLines.Order());
        Assert.Equal("src/demo/Input.cs", evalCase.Path);
    }

    [Theory]
    [InlineData("ai-order-lookup", 18, "return 0;")]
    [InlineData("ai-checkout-total", 8, "return discounted + 5;")]
    public void Expected_suggestions_are_read_and_point_at_real_code(string name, int line, string code)
    {
        var evalCase = EvalCase.LoadAll().Single(c => c.Name == name);

        Assert.Contains(line, Assert.Single(evalCase.ExpectedSuggestions).Lines);
        Assert.Equal(code, evalCase.Text.Split('\n')[line - 1].Trim());
    }

    [Fact]
    public void Expected_suggestions_are_optional() =>
        Assert.Empty(EvalCase.LoadAll().Single(c => c.Name == "clean-no-findings").ExpectedSuggestions);
}

using ReviewPilot.Api.Reviews;
using ReviewPilot.Eval;

namespace ReviewPilot.Tests;

public class EvalScorerCaughtTests
{
    private static readonly ExpectedSuggestion MissingOrder = new([16, 18]);
    private static readonly ExpectedSuggestion MagicNumber = new([21]);

    private static CheckResult Caught(ExpectedSuggestion[] expected, params int[] suggestedLines) =>
        EvalScorer.Caught(expected, [.. suggestedLines.Select(l => new AiSuggestion("src/demo/Input.cs", l, "code", "Why?"))]);

    [Theory]
    [InlineData(16)]
    [InlineData(18)]
    public void Any_of_the_lines_counts_as_caught(int line)
    {
        var result = Caught([MissingOrder], line);

        Assert.Equal((1, 1), (result.Passed, result.Total));
        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Reports_a_missed_problem_by_its_first_line()
    {
        var result = Caught([MissingOrder, MagicNumber], 21);

        Assert.Equal((1, 2), (result.Passed, result.Total));
        Assert.Equal(["missed the problem on line 16"], result.Problems);
    }

    [Fact]
    public void Lists_missed_problems_first_then_extra_suggestions()
    {
        var result = Caught([MagicNumber], 5);

        Assert.Equal((0, 1), (result.Passed, result.Total));
        Assert.Equal(["missed the problem on line 21", "extra suggestion on line 5"], result.Problems);
    }

    [Fact]
    public void Two_suggestions_for_one_problem_count_once_and_are_not_extra()
    {
        var result = Caught([MissingOrder], 16, 18);

        Assert.Equal((1, 1), (result.Passed, result.Total));
        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Clean_code_must_get_no_suggestions()
    {
        Assert.Empty(Caught([]).Problems);
        Assert.Equal(["extra suggestion on line 9"], Caught([], 9).Problems);
    }
}

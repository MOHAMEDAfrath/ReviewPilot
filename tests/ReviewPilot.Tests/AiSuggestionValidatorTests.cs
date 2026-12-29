using ReviewPilot.Api.Analysis;
using ReviewPilot.Api.GitHub;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Tests;

public class AiSuggestionValidatorTests
{
    // Line 1 is unchanged; lines 2 to 7 were changed by the pull request. Line 7 is blank.
    private static readonly SourceFile Order = new(
        "src/Order.cs",
        "class Order {\n    int A() => 0;\n    int B() => 5;\n    int C() => 7;\n    int D() => 9;\n}\n",
        new HashSet<int> { 2, 3, 4, 5, 6, 7 });

    private static AiSuggestion Suggestion(
        string path = "src/Order.cs", int line = 2, string quote = "int A() => 0;", string body = "Why always 0?") =>
        new(path, line, quote, body);

    private static IReadOnlyList<AiSuggestion> Keep(params AiSuggestion[] suggestions) =>
        AiSuggestionValidator.Keep(suggestions, [Order], []);

    [Fact]
    public void Keeps_a_suggestion_that_quotes_a_changed_line() =>
        Assert.Equal([Suggestion()], Keep(Suggestion()));

    [Fact]
    public void Ignores_spaces_around_the_quote() =>
        Assert.Single(Keep(Suggestion(quote: "      int A() => 0; ")));

    [Fact]
    public void Works_with_Windows_line_endings()
    {
        var windows = Order with { Text = Order.Text.Replace("\n", "\r\n") };

        Assert.Single(AiSuggestionValidator.Keep([Suggestion()], [windows], []));
    }

    [Theory]
    [InlineData("src/Other.cs", 2, "int A() => 0;")]  // not a file in the pull request
    [InlineData("src/Order.cs", 1, "class Order {")]  // real code, but not a changed line
    [InlineData("src/Order.cs", 3, "int A() => 0;")]  // real code, but on another line
    [InlineData("src/Order.cs", 2, "int A() => 1;")]  // invented code
    [InlineData("src/Order.cs", 2, "0")]              // only a part of the line
    [InlineData("src/Order.cs", 0, "int A() => 0;")]  // no such line
    [InlineData("src/Order.cs", 99, "int A() => 0;")] // no such line
    [InlineData("src/Order.cs", 7, " ")]              // a blank quote on a blank line
    public void Drops_a_suggestion_that_does_not_match_the_code(string path, int line, string quote) =>
        Assert.Empty(Keep(Suggestion(path, line, quote)));

    [Fact]
    public void Drops_a_suggestion_without_a_body() =>
        Assert.Empty(Keep(Suggestion(body: " ")));

    [Fact]
    public void Drops_a_suggestion_on_a_line_that_has_a_finding()
    {
        var finding = new Finding("src/Order.cs", 2, "CA2200", "Re-throwing changes stack information");

        Assert.Empty(AiSuggestionValidator.Keep([Suggestion()], [Order], [finding]));
    }

    [Fact]
    public void Keeps_only_the_first_suggestion_for_a_line() =>
        Assert.Equal([Suggestion(body: "First")], Keep(Suggestion(body: "First"), Suggestion(body: "Second")));

    [Fact]
    public void Keeps_the_first_three_that_pass()
    {
        var a = Suggestion();
        var b = Suggestion(line: 3, quote: "int B() => 5;");
        var c = Suggestion(line: 4, quote: "int C() => 7;");
        var d = Suggestion(line: 5, quote: "int D() => 9;");

        // The dropped one must not use up one of the three places.
        Assert.Equal([a, b, c], Keep(Suggestion(quote: "invented"), a, b, c, d));
    }
}

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using ReviewPilot.Api.Analysis;
using ReviewPilot.Api.GitHub;
using ReviewPilot.Api.Reviews;

namespace ReviewPilot.Eval;

/// <summary>The result of one check on one case: "Passed of Total", plus what went wrong.</summary>
public sealed record CheckResult(int Passed, int Total, IReadOnlyList<string> Problems)
{
    public override string ToString() => Total == 0 ? "-" : $"{Passed}/{Total}";
}

/// <summary>
/// Deterministic checks: each one is computed by code, never judged by a person or a model.
/// </summary>
public static class EvalScorer
{
    /// <summary>Did Roslyn report every expected finding? Extra findings are listed but don't fail.</summary>
    public static CheckResult Found(IReadOnlyList<ExpectedFinding> expected, IReadOnlyList<Finding> findings)
    {
        var actual = findings.Select(f => new ExpectedFinding(f.RuleId, f.Line)).ToHashSet();
        var problems = expected.Where(e => !actual.Contains(e)).Select(e => $"missing {e.RuleId} on line {e.Line}")
            .Concat(actual.Except(expected).Select(a => $"extra {a.RuleId} on line {a.Line}"))
            .ToList();

        return new CheckResult(expected.Count(actual.Contains), expected.Count, problems);
    }

    /// <summary>Does every finding have a comment (after ReviewValidator) with exactly its ids?</summary>
    public static CheckResult Covered(IReadOnlyList<Finding> findings, ReviewResult review)
    {
        var commented = review.Comments.Select(c => (c.Path, c.Line, c.RuleId)).ToHashSet();
        var missing = findings.Where(f => !commented.Contains((f.Path, f.Line, f.RuleId))).ToList();

        return new CheckResult(
            findings.Count - missing.Count,
            findings.Count,
            [.. missing.Select(f => $"no comment for {f.RuleId} on line {f.Line}")]);
    }

    /// <summary>
    /// Roslyn grades Gemini: put each suggestion in place of its line and analyse again.
    /// A suggestion passes if its finding is gone and it adds no syntax errors
    /// (otherwise replacing the line with rubbish would also make the finding go away).
    /// </summary>
    public static async Task<CheckResult> FixesAsync(SourceFile file, ReviewResult review, IRoslynReviewer roslyn)
    {
        var withSuggestion = review.Comments.Where(c => !string.IsNullOrWhiteSpace(c.Suggestion)).ToList();
        var problems = new List<string>();
        var errorsBefore = SyntaxErrors(file.Text);

        foreach (var comment in withSuggestion)
        {
            var lines = file.Text.Split('\n');
            lines[comment.Line - 1] = comment.Suggestion!;
            var fixedText = string.Join("\n", lines);

            if (SyntaxErrors(fixedText) > errorsBefore)
            {
                problems.Add($"suggestion for {comment.RuleId} on line {comment.Line} breaks the syntax");
                continue;
            }

            var after = await roslyn.AnalyzeAsync([file with { Text = fixedText }]);
            if (after.Any(f => f.RuleId == comment.RuleId && f.Line == comment.Line))
                problems.Add($"suggestion for {comment.RuleId} on line {comment.Line} doesn't fix it");
        }

        return new CheckResult(withSuggestion.Count - problems.Count, withSuggestion.Count, problems);
    }

    private static int SyntaxErrors(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest))
            .GetDiagnostics()
            .Count(d => d.Severity == DiagnosticSeverity.Error);

    /// <summary>
    /// Is every comment body short and in its own words? A body passes if it has at most
    /// 3 sentences (count the non-blank pieces when the text is split on '.', '!' and '?')
    /// and does not contain its finding's Roslyn message (ignoring case).
    /// Each failing comment adds one problem.
    /// </summary>
    public static CheckResult Concise(ReviewResult review, IReadOnlyList<Finding> findings)
    {
        var passed = 0;
        var problems = new List<string>();
        foreach (var comment in review.Comments)
        {
            // A sentence ends with . ! or ? before a space or the end: the dot in "Stream.Read" doesn't count.
            var sentences = Regex.Split(comment.Body, @"[.!?]+(?=\s|$)").Count(x => !string.IsNullOrWhiteSpace(x));
            var finding = findings.FirstOrDefault(x=>x.Path == comment.Path && x.Line == comment.Line && x.RuleId ==comment.RuleId);
            var repeats = finding!= null && comment.Body.Contains(finding.Message,StringComparison.OrdinalIgnoreCase);
            if (sentences <= 3 && !repeats) passed++;
            else problems.Add($"comment on line {comment.Line} is too long or repeats the rule");


        }
        return new CheckResult(passed,review.Comments.Count,problems);
    }

    /// <summary>
    /// Did the AI suggestions catch every planted design problem? A problem is caught when at
    /// least one suggestion is on one of its lines. Problems are listed in this order:
    /// "missed the problem on line {first of its lines}" for each one not caught, then
    /// "extra suggestion on line {line}" for each suggestion that is on nobody's lines.
    /// Extra suggestions are listed but don't change Passed or Total.
    /// </summary>
    public static CheckResult Caught(
        IReadOnlyList<ExpectedSuggestion> expected, IReadOnlyList<AiSuggestion> suggestions)
    {
        var problems = new List<string>();
        var caught = 0;
        foreach (var problem in expected)
        {
            if (suggestions.Any(s => problem.Lines.Contains(s.Line))) caught++;
            else problems.Add($"missed the problem on line {problem.Lines[0]}");
        }

        foreach (var suggestion in suggestions)
        {
            if (!expected.Any(e => e.Lines.Contains(suggestion.Line)))
                problems.Add($"extra suggestion on line {suggestion.Line}");
        }

        return new CheckResult(caught,expected.Count, problems);
    }
}

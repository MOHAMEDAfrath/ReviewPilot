using ReviewPilot.Api.Analysis;
using ReviewPilot.Api.GitHub;

namespace ReviewPilot.Api.Reviews;

/// <summary>
/// Checks that a suggestion is about code that really exists on a changed line.
/// It can't check that the opinion is right.
/// </summary>
public static class AiSuggestionValidator
{
    public const int MaxSuggestions = 3;

    /// <summary>
    /// Keeps the first <see cref="MaxSuggestions"/> suggestions, in order, that pass every check:
    /// <list type="number">
    /// <item>Body and QuotedCode are not blank.</item>
    /// <item>Path is one of the files.</item>
    /// <item>Line is one of that file's changed lines.</item>
    /// <item>QuotedCode is the whole text of that line, ignoring spaces at both ends.</item>
    /// <item>No Roslyn finding, and no suggestion already kept, is on the same path and line.</item>
    /// </list>
    /// </summary>
    public static IReadOnlyList<AiSuggestion> Keep(
        IReadOnlyList<AiSuggestion> suggestions,
        IReadOnlyList<SourceFile> files,
        IReadOnlyList<Finding> findings)
    {
        var kept = new List<AiSuggestion>();
        var taken = findings.Select(f => (f.Path, f.Line)).ToHashSet();
        foreach (var suggestion in suggestions)
        {
            if (string.IsNullOrWhiteSpace(suggestion.Body) || string.IsNullOrWhiteSpace(suggestion.QuotedCode)) continue;
            var file = files.FirstOrDefault(f => f.Path == suggestion.Path);
            if (file is null) continue;
            if (!file.ChangedLines.Contains(suggestion.Line)) continue;
            var lines = file.Text.Split('\n');
            if (suggestion.Line > lines.Length) continue;               
            if (lines[suggestion.Line-1].Trim() != suggestion.QuotedCode.Trim()) continue;
            if (!taken.Add((suggestion.Path, suggestion.Line))) continue;
            kept.Add(suggestion);
            if(kept.Count == MaxSuggestions) break;
        }

        return kept;

    }
}

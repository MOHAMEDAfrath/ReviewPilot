using System.ComponentModel;

namespace ReviewPilot.Api.Reviews;

// Like ReviewComment, the [Description] texts will be part of the JSON schema Gemini receives.

/// <summary>
/// A design or logic idea from the model itself, not from a Roslyn finding.
/// It is an opinion, so it is checked and labelled separately.
/// </summary>
public sealed record AiSuggestion(
    [property: Description("The file path, copied exactly from the diff.")]
    string Path,
    [property: Description("The line number in the new version of the file.")]
    int Line,
    [property: Description("The whole line of code at that line number, copied exactly.")]
    string QuotedCode,
    [property: Description("Plain-English explanation of the problem and what to do instead.")]
    string Body);

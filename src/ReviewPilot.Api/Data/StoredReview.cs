namespace ReviewPilot.Api.Data;

public class StoredReview
{
    public long Id { get; set; }
    public string Owner { get; set; } = string.Empty;
    public string Repo { get; set; } = string.Empty;
    public int PullRequestNumber { get; set; }
    public string HeadSha { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string PromptVersion { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long DurationMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<StoredFinding> Findings { get; set; } = [];
    public List<StoredComment> Comments { get; set; } = [];

}

public class StoredFinding
{
    public string Path { get; set; } = string.Empty;
    public int Line { get; set; }
    public string RuleId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

}

public class StoredComment
{
    public string Path { get; set; } = string.Empty;
    public int Line { get; set; }
    public string RuleId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? Suggestion { get; set; }
}
using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using ReviewPilot.Api.GitHub;

namespace ReviewPilot.Api.Analysis;

/// <summary>One problem Roslyn found, on a line the PR changed. Line is 1-based.</summary>
public sealed record Finding(string Path, int Line, string RuleId, string Message);

public interface IRoslynReviewer
{
    /// <summary>Runs the analyzers and returns findings on changed lines only.</summary>
    Task<IReadOnlyList<Finding>> AnalyzeAsync(
        IReadOnlyList<SourceFile> files, CancellationToken cancellationToken = default);
}

public sealed class RoslynReviewer(
    IEnumerable<DiagnosticAnalyzer> analyzers, ILogger<RoslynReviewer> logger) : IRoslynReviewer
{
    // The assemblies of the .NET runtime this app runs on, so Roslyn knows types
    // like string and Task. Loaded once, on first use, because there are hundreds.
    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(() =>
        ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray());

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    private readonly ImmutableArray<DiagnosticAnalyzer> _analyzers = [.. analyzers];

    /// <summary>The analyzers ReviewPilot runs on every pull request.</summary>
    public static RoslynReviewer CreateDefault(ILogger<RoslynReviewer> logger) =>
        new([new EmptyCatchAnalyzer()], logger);

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(
        IReadOnlyList<SourceFile> files, CancellationToken cancellationToken = default)
    {
        if (files.Count == 0)
            return [];

        // Roslyn only parses the text here. Nothing from the PR is built or run.
        var trees = files.Select(f =>
            CSharpSyntaxTree.ParseText(f.Text, ParseOptions, f.Path, cancellationToken: cancellationToken));

        var compilation = CSharpCompilation.Create(
            "ReviewPilotAnalysis",
            trees,
            References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        // Analyzer diagnostics only: compiler errors like "type not found" are expected,
        // because we only have the changed files, not the whole project.
        var diagnostics = await compilation
            .WithAnalyzers(_analyzers)
            .GetAnalyzerDiagnosticsAsync(cancellationToken);

        var changedLines = files.ToDictionary(f => f.Path, f => f.ChangedLines);
        var findings = new List<Finding>();
        foreach (var diagnostic in diagnostics)
        {
            // AD0001 means an analyzer threw. Roslyn catches it, so log it or it goes unnoticed.
            if (diagnostic.Id == "AD0001")
            {
                logger.LogWarning("An analyzer failed: {Message}",
                    diagnostic.GetMessage(CultureInfo.InvariantCulture));
                continue;
            }

            if (!diagnostic.Location.IsInSource)
                continue;

            var span = diagnostic.Location.GetLineSpan();
            var line = span.StartLinePosition.Line + 1; // Roslyn counts from 0, GitHub from 1

            if (changedLines.TryGetValue(span.Path, out var lines) && lines.Contains(line))
            {
                findings.Add(new Finding(
                    span.Path, line, diagnostic.Id, diagnostic.GetMessage(CultureInfo.InvariantCulture)));
            }
        }

        return [.. findings.OrderBy(f => f.Path, StringComparer.Ordinal).ThenBy(f => f.Line)];
    }
}

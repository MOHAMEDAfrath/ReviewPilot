using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ReviewPilot.Api.Analysis;

/// <summary>
/// The built-in .NET analyzer rules (CA...) that ReviewPilot runs, loaded from the
/// Microsoft.CodeAnalysis.NetAnalyzers DLLs copied to "analyzers/" at build time.
/// </summary>
public static class NetAnalyzerRules
{
    /// <summary>
    /// Hand-picked rules that find real bugs and work on the changed files alone.
    /// Each one has a test in NetAnalyzerRulesTests.
    /// </summary>
    public static readonly IReadOnlySet<string> RuleIds = new HashSet<string>
    {
        "CA2200", // throw ex; loses the stack trace
        "CA2016", // forward the CancellationToken
        "CA1806", // result of a call is ignored
        "CA2201", // throwing a reserved exception type, like Exception
        "CA2208", // wrong parameter name in an ArgumentException
        "CA1849", // blocking call inside an async method
        "CA1854", // ContainsKey then indexer: use TryGetValue
        "CA2017", // logging template and argument count don't match
        "CA2254", // logging template isn't a constant
    };

    private static readonly Lazy<IReadOnlyList<DiagnosticAnalyzer>> Analyzers = new(LoadAnalyzers);

    /// <summary>The analyzers that report at least one rule in <see cref="RuleIds"/>.</summary>
    public static IReadOnlyList<DiagnosticAnalyzer> Load() => Analyzers.Value;

    private static IReadOnlyList<DiagnosticAnalyzer> LoadAnalyzers()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "analyzers");
        var paths = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.dll") : [];
        if (paths.Length == 0)
            throw new InvalidOperationException($"No analyzer DLLs found in {folder}. Check the build copies them.");

        // Load all first: the C# DLL depends on the shared one.
        var assemblies = paths.Select(AssemblyLoadContext.Default.LoadFromAssemblyPath).ToList();

        return assemblies
            .SelectMany(LoadableTypes)
            .Where(t => !t.IsAbstract
                && typeof(DiagnosticAnalyzer).IsAssignableFrom(t)
                && t.GetCustomAttribute<DiagnosticAnalyzerAttribute>()?.Languages.Contains(LanguageNames.CSharp) == true)
            .Select(t => (DiagnosticAnalyzer)Activator.CreateInstance(t)!)
            .Where(a => a.SupportedDiagnostics.Any(d => RuleIds.Contains(d.Id)))
            .ToList();
    }

    /// <summary>
    /// The DLLs also hold code fixes (Visual Studio's light-bulb actions), which need
    /// Microsoft.CodeAnalysis.Workspaces. We don't ship it, so those types fail to load;
    /// the analyzers don't need it, so keep every type that did load.
    /// </summary>
    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }
}

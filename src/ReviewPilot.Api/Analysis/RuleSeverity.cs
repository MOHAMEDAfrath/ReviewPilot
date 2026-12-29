using System.Text.Json.Serialization;

namespace ReviewPilot.Api.Analysis;

/// <summary>How serious a finding is, from least to most. Sent as text ("High") in JSON, not as a number.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Severity>))]
public enum Severity
{
    /// <summary>Slower or less clear code.</summary>
    Low,

    /// <summary>Causes trouble in some situations, or makes bugs hard to trace.</summary>
    Medium,

    /// <summary>Likely wrong results, lost errors or a crash.</summary>
    High,

    /// <summary>Attackers could use it.</summary>
    Critical,
}

/// <summary>A fixed level for each rule. Gemini never chooses it, so it is always the same.</summary>
public static class RuleSeverity
{
    public static readonly IReadOnlyDictionary<string, Severity> Levels = new Dictionary<string, Severity>
    {
        [HardcodedSecretAnalyzer.RuleId] = Severity.Critical, // a password or key in the code
        ["CA2100"] = Severity.Critical, // SQL built from text: possible SQL injection
        ["CA5351"] = Severity.Critical, // broken cryptography, like MD5

        [EmptyCatchAnalyzer.RuleId] = Severity.High, // empty catch: the error is lost
        [AsyncVoidAnalyzer.RuleId] = Severity.High, // async void: an exception can crash the app
        ["CA5350"] = Severity.High, // weak cryptography, like SHA1
        ["CA2012"] = Severity.High, // ValueTask awaited twice
        ["CA2013"] = Severity.High, // ReferenceEquals on value types is always false
        ["CA2014"] = Severity.High, // stackalloc in a loop can overflow the stack
        ["CA2021"] = Severity.High, // Cast/OfType to a type the items can never be
        ["CA2022"] = Severity.High, // Stream.Read may read fewer bytes than asked
        ["CA2241"] = Severity.High, // string.Format placeholders and arguments don't match
        ["CA2242"] = Severity.High, // comparing with NaN is always false
        ["CA2247"] = Severity.High, // wrong options enum for TaskCompletionSource

        ["CA2200"] = Severity.Medium, // throw ex; loses the stack trace
        ["CA2016"] = Severity.Medium, // CancellationToken not passed on
        ["CA1849"] = Severity.Medium, // blocking call inside an async method
        ["CA1806"] = Severity.Medium, // result of a call is ignored
        ["CA1001"] = Severity.Medium, // owns a disposable field but isn't disposable
        ["CA2017"] = Severity.Medium, // logging template and argument count don't match
        ["CA2219"] = Severity.Medium, // throwing in finally hides the first exception
        ["CA2245"] = Severity.Medium, // property assigned to itself

        ["CA1854"] = Severity.Low, // ContainsKey then indexer
        ["CA1869"] = Severity.Low, // new JsonSerializerOptions for every call
        ["CA2201"] = Severity.Low, // throwing a general type, like Exception
        ["CA2208"] = Severity.Low, // wrong parameter name in an ArgumentException
        ["CA2254"] = Severity.Low, // logging template isn't a constant
    };

    /// <summary>The level of a rule. Medium for an unknown one, such as a removed rule in an old review.</summary>
    public static Severity For(string ruleId) => Levels.GetValueOrDefault(ruleId, Severity.Medium);
}

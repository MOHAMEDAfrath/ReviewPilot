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
        [RawSqlAnalyzer.Id] = Severity.Critical, // raw SQL built from text (EF Core, Dapper)
        [CertificateCheckAnalyzer.Id] = Severity.Critical, // accepts any certificate
        [TypeNameHandlingAnalyzer.Id] = Severity.Critical, // JSON that chooses its own types: attackers can run code
        ["CA2300"] = Severity.Critical, // BinaryFormatter: attackers can run code
        ["CA3006"] = Severity.Critical, // user input used to start a program
        ["CA5389"] = Severity.Critical, // zip entry can write outside its folder
        ["CA5390"] = Severity.Critical, // encryption key in the code
        ["CA5405"] = Severity.Critical, // token check that always passes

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
        [UnawaitedCallAnalyzer.Id] = Severity.High, // async call that is not awaited, on a type from another file
        [NullResultAnalyzer.Id] = Severity.High, // FirstOrDefault().Name crashes when nothing is found
        [IntegerDivisionAnalyzer.Id] = Severity.High, // whole-number division stored as a decimal number
        [LoggedSecretAnalyzer.Id] = Severity.High, // password or key written to the log
        [SharedCollectionAnalyzer.Id] = Severity.High, // static collection changed without a lock
        ["CA2011"] = Severity.High, // property that sets itself forever
        ["CA2018"] = Severity.High, // Buffer.BlockCopy counts bytes, not items
        ["CA2019"] = Severity.High, // ThreadStatic field with an initial value only one thread sees
        ["CA2025"] = Severity.High, // object disposed while a task still uses it
        ["CA2248"] = Severity.High, // HasFlag with another enum always throws
        ["CA2259"] = Severity.High, // ThreadStatic on a non-static field does nothing
        ["CA2261"] = Severity.High, // SuppressThrowing on a Task with a result throws
        ["CA2350"] = Severity.High, // DataTable.ReadXml with untrusted data
        ["CA5358"] = Severity.High, // unsafe cipher mode, like ECB
        ["CA5364"] = Severity.High, // outdated security protocol, like SSL 3
        ["CA5379"] = Severity.High, // password hashing with a weak algorithm
        ["CA5380"] = Severity.High, // certificate added to the trusted root store
        ["CA5387"] = Severity.High, // password hashing with too few rounds
        ["CA5397"] = Severity.High, // outdated TLS version
        ["CA5404"] = Severity.High, // token check switched off, like expiry
        ["CS0251"] = Severity.High, // negative array index
        ["CS0472"] = Severity.High, // comparing a value type with null: always the same answer
        ["CS0642"] = Severity.High, // a stray ; ends the if or loop early
        ["CS0652"] = Severity.High, // comparing with a number the type can never hold
        ["CS0665"] = Severity.High, // = instead of == in a condition
        ["CS1718"] = Severity.High, // variable compared with itself
        ["CS4014"] = Severity.High, // async call that is not awaited

        ["CA2200"] = Severity.Medium, // throw ex; loses the stack trace
        ["CA2016"] = Severity.Medium, // CancellationToken not passed on
        ["CA1849"] = Severity.Medium, // blocking call inside an async method
        ["CA1806"] = Severity.Medium, // result of a call is ignored
        ["CA1001"] = Severity.Medium, // owns a disposable field but isn't disposable
        ["CA2017"] = Severity.Medium, // logging template and argument count don't match
        ["CA2219"] = Severity.Medium, // throwing in finally hides the first exception
        ["CA2245"] = Severity.Medium, // property assigned to itself
        [BlockingTaskAnalyzer.Id] = Severity.Medium, // .Result or .Wait() can block forever
        [InsecureCookieAnalyzer.Id] = Severity.Medium, // cookie also sent without HTTPS
        ["CA1065"] = Severity.Medium, // exception thrown where nobody expects one, like a property or ToString
        ["CA1069"] = Severity.Medium, // two enum members with the same value
        ["CA1851"] = Severity.Medium, // an IEnumerable read twice may run its query twice
        ["CA2000"] = Severity.Medium, // disposable object that is never disposed
        ["CA2002"] = Severity.Medium, // lock on this, a type or a string, which other code can lock too
        ["CA2023"] = Severity.Medium, // broken braces in a logging template
        ["CA2024"] = Severity.Medium, // EndOfStream blocks in async code
        ["CA2027"] = Severity.Medium, // Task.Delay keeps running after WhenAny
        ["CA2213"] = Severity.Medium, // disposable field that Dispose forgets
        ["CA2214"] = Severity.Medium, // virtual method called in a constructor
        ["CA2215"] = Severity.Medium, // Dispose does not call the base class
        ["CA2244"] = Severity.Medium, // same key twice in an initializer: the first value is lost
        ["CA2246"] = Severity.Medium, // object and its member assigned in one statement
        ["CA2264"] = Severity.Medium, // null check on a value that can never be null
        ["CA2265"] = Severity.Medium, // Span compared with null
        ["CS0162"] = Severity.Medium, // code that can never run
        ["CS0659"] = Severity.Medium, // Equals without GetHashCode
        ["CS1717"] = Severity.Medium, // variable assigned to itself
        ["CS8509"] = Severity.Medium, // switch that misses a value

        ["CA1854"] = Severity.Low, // ContainsKey then indexer
        ["CA1869"] = Severity.Low, // new JsonSerializerOptions for every call
        ["CA2201"] = Severity.Low, // throwing a general type, like Exception
        ["CA2208"] = Severity.Low, // wrong parameter name in an ArgumentException
        ["CA2254"] = Severity.Low, // logging template isn't a constant
        ["CA1827"] = Severity.Low, // Count() > 0: use Any()
        ["CA1828"] = Severity.Low, // CountAsync() > 0: use AnyAsync()
        ["CA1829"] = Severity.Low, // Count() on a list: use its Count property
        ["CA1841"] = Severity.Low, // Keys.Contains: use ContainsKey
        ["CA1853"] = Severity.Low, // ContainsKey before Remove is not needed
        ["CA1864"] = Severity.Low, // ContainsKey then Add: use TryAdd
        ["CA1868"] = Severity.Low, // Contains before a set's Add or Remove is not needed
        ["CA1871"] = Severity.Low, // ThrowIfNull boxes a nullable struct
        ["CA2028"] = Severity.Low, // Regex.IsMatch before Regex.Match is not needed
    };

    /// <summary>The level of a rule. Medium for an unknown one, such as a removed rule in an old review.</summary>
    public static Severity For(string ruleId) => Levels.GetValueOrDefault(ruleId, Severity.Medium);
}

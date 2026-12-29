namespace ReviewPilot.Api.Analysis;

/// <summary>Decides whether a name and a value look like a hardcoded secret. Used by RP0003.</summary>
public static class SecretText
{
    // No plain "token": it has too many harmless uses.
    private static readonly string[] SecretWords =
        ["password", "passwd", "pwd", "secret", "apikey", "accesstoken"];

    /// <summary>
    /// True if the name ends with a secret word, in any case and with or without underscores
    /// or dashes: dbPassword, _password, API_KEY. Not passwordLabel.
    /// </summary>
    public static bool IsSecretName(string name)
    {
        var letters = name.Replace("_", "").Replace("-", "");
        return SecretWords.Any(word => letters.EndsWith(word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// False for text that is clearly not a secret: empty, a sentence, a placeholder such as
    /// "&lt;your-key&gt;" or "***", or only the name of a field, such as "Password".
    /// </summary>
    public static bool IsRealValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (value.Contains(' ')) return false;             // a sentence, such as an error message
        if (value[0] is '<' or '{') return false;          // a placeholder: <your-key>, {password}
        if (value.Distinct().Count() == 1) return false;   // a placeholder: ***, xxxxxxxx
        if (IsSecretName(value)) return false;             // only the name of a field: Password
        return true;
    }
}

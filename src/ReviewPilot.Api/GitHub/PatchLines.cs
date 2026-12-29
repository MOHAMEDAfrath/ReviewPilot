using System.Text.RegularExpressions;

namespace ReviewPilot.Api.GitHub;

public static class PatchLines
{
    public static IReadOnlySet<int> ChangedLines(string patch)
    {
        var changed = new HashSet<int>();
        int counter = 0;
        var lines = patch.Split('\n');
        foreach (var line in lines)
        {
            if (line.StartsWith("@@"))
            {
                string pattern = @"\+([0-9]+)";
                var match = Regex.Match(line, pattern);
                if (match.Success)
                {
                    counter = int.Parse(match.Groups[1].Value);
                }
            }
            else if (line.StartsWith(' '))
            {
                counter++;
            }
            else if (line.StartsWith('+'))
            {
                changed.Add(counter);
                counter++;
            }
        }

        return changed;
    }

    /// <summary>
    /// Puts the new file's line number in front of every added and unchanged line, so the
    /// model can copy the number instead of counting: "+return 0;" becomes "18 +return 0;".
    /// Removed lines and hunk headers stay as they are.
    /// </summary>
    public static string Number(string patch)
    {
        var lines = patch.Split('\n');
        var next = 0; // 0 until the first hunk header says where we are
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith("@@"))
            {
                var match = Regex.Match(lines[i], @"\+([0-9]+)");
                next = match.Success ? int.Parse(match.Groups[1].Value) : 0;
            }
            else if (next > 0 && (lines[i].StartsWith('+') || lines[i].StartsWith(' ')))
            {
                lines[i] = $"{next++} {lines[i]}";
            }
        }

        return string.Join('\n', lines);
    }
}

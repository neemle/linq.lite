using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

// A job runs on an image GitHub hosts, or its runner expression keeps a fork's pull request off the project's own.
internal static class RunnerRules
{
    private const string Image = @"(ubuntu|windows|macos)-(latest|[0-9]+(\.[0-9]+)?)(-arm)?";

    private const string Guard = @"\(github\.event_name == 'push' \|\| "
        + @"github\.event\.pull_request\.head\.repo\.full_name == github\.repository\)";

    private static readonly string[] Allowed =
    [
        "^" + Image + "$",
        @"^\$\{\{ matrix\.[a-z]+ == '[a-z0-9]+' && '" + Image + @"' \|\| '" + Image + @"' \}\}$",
        @"^\$\{\{ " + Guard + @" && (((?!\|\|).)* && )?fromJSON\('\[[^\]]*\]'\) \|\| '" + Image + @"' \}\}$",
    ];

    public static IEnumerable<string> Problems(string file, string[] lines)
    {
        return Enumerable.Range(0, lines.Length)
            .Where(at => !IsKept(lines, at))
            .Select(at => $"line {at + 1} of {file}: a job that may use a self-hosted runner lacks the fork guard");
    }

    private static bool IsKept(string[] lines, int at)
    {
        var key = Regex.Match(lines[at], @"^(\s*(?:-\s+)?)[""']?runs-on[""']?\s*:(.*)$");
        if (!key.Success)
        {
            // A job in braces, or one a workflow of another repository runs, shows no runner to read.
            return !Regex.IsMatch(lines[at], @"^[^#]*[{,]\s*[""']?runs-on[""']?\s*:|^    uses:\s*(?!\./)");
        }

        var value = Value(lines, at, key.Groups[1].Length, key.Groups[2].Value.Trim());
        return Allowed.Any(form => Regex.IsMatch(value, form));
    }

    private static string Value(string[] lines, int at, int column, string first)
    {
        var more = lines.Skip(at + 1)
            .TakeWhile(line => line.Trim().Length == 0 || line.Length - line.TrimStart().Length > column)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);
        var head = Regex.IsMatch(first, @"^[>|][+-]?$") ? "" : first;
        return string.Join(' ', more.Prepend(head)).Trim();
    }
}

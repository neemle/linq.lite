using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoSources
{
    private readonly List<(string File, string[] Lines)> files;

    public DemoSources(string folder)
    {
        files = Directory.GetFiles(folder, "*.cs")
            .Order(StringComparer.Ordinal)
            .Select(path => (Path.GetFileName(path), File.ReadAllLines(path)))
            .ToList();
    }

    public IReadOnlyList<string> Scenarios =>
        files.SelectMany(file => file.Lines.Where(IsScenario)).ToList();

    // Every scenario from its first line to the end of its chain, where the calls it covers are written.
    public string Written => string.Join('\n', files.SelectMany(file => file.Lines
        .Index()
        .Where(line => IsScenario(line.Item))
        .SelectMany(line => Body(file.Lines, line.Index))));

    public DemoScenario? Find(string name)
    {
        var mark = $"new(\"{name}\",";
        foreach (var (file, lines) in files)
        {
            var site = Array.FindIndex(lines, line => line.Contains(mark, StringComparison.Ordinal));
            if (site < 0)
            {
                continue;
            }

            var chain = Chain(lines, site);
            return new DemoScenario(name, $"{file}:{chain + 1}", Calls(lines, chain));
        }

        return null;
    }

    // The chain is the body of the scenario's lambda: on the line of its arrow, or on the line behind it.
    private static int Chain(string[] lines, int site)
    {
        var arrow = Array.FindIndex(
            lines, site, line => !line.EndsWith('(') && line.Contains("=>", StringComparison.Ordinal));
        return arrow >= 0 && lines[arrow].EndsWith("=>", StringComparison.Ordinal) ? arrow + 1 : arrow;
    }

    private static bool IsScenario(string line)
    {
        return Regex.IsMatch(line, "^ *new\\(\"");
    }

    private static IEnumerable<string> Body(string[] lines, int site)
    {
        var chain = Chain(lines, site);
        return chain < 0 ? [lines[site]] : lines[site..chain].Concat(Continued(lines, chain));
    }

    private static IEnumerable<string> Continued(string[] lines, int chain)
    {
        return lines.Skip(chain + 1).TakeWhile(line => Regex.IsMatch(line, @"^ *\.")).Prepend(lines[chain]);
    }

    private static List<string> Calls(string[] lines, int chain)
    {
        if (chain < 0)
        {
            return [];
        }

        return Continued(lines, chain)
            .SelectMany(line => Clauses(line).Concat(Regex.Matches(line, @"\.([A-Za-z]*)\(")
                .Select(match => match.Groups[1].Value)))
            .Where(call => call.Length > 0)
            .ToList();
    }

    // The calls of a query of one from, where clauses and a select, which the compiler elides after a where.
    private static IEnumerable<string> Clauses(string line)
    {
        var query = Regex.Match(line, @"\bfrom (\w+) in ");
        if (!query.Success)
        {
            return [];
        }

        var wheres = Regex.Matches(line, @"\bwhere ").Select(_ => "Where").ToList();
        var elided = wheres.Count > 0 && Regex.IsMatch(line, @"\bselect " + query.Groups[1].Value + @" *\)");
        return elided ? wheres : wheres.Append("Select");
    }
}

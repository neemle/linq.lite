using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class UnitsTableCheck(string document, TextWriter output, TextWriter error)
{
    private static readonly Regex Declaration =
        new(@"^\s*([a-z]+\s+)*class\s+([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.CultureInvariant);

    public int Run(string directory)
    {
        var folders = Directory.Exists(directory) ? Directory.GetDirectories(directory) : [];
        var declared = folders.SelectMany(Classes).ToList();
        if (declared.Count == 0)
        {
            error.WriteLine($"no class declaration found in the files of {directory}");
            return 2;
        }

        var rows = File.Exists(document) ? Rows(File.ReadAllLines(document)) : [];
        if (rows.Count == 0)
        {
            error.WriteLine($"no '| Reference class |' table with rows in {document}");
            return 2;
        }

        return Verdict(declared, rows, folders.Length);
    }

    private static IEnumerable<(string Name, string Branch)> Classes(string folder)
    {
        var branch = Path.GetFileName(folder);
        return Directory.GetFiles(folder, "*.cs")
            .SelectMany(File.ReadLines)
            .Select(line => Declaration.Match(line))
            .Where(match => match.Success && match.Groups[2].Value != "Enumerable")
            .Select(match => (match.Groups[2].Value, branch));
    }

    private static List<string> Rows(string[] lines)
    {
        var rows = new List<string>();
        var table = false;
        foreach (var line in lines)
        {
            if (line.StartsWith("| Reference class |", StringComparison.Ordinal))
            {
                table = true;
            }
            else if (table && line.StartsWith('|'))
            {
                AddRow(rows, line.Split('|')[1].Replace(" ", "").Replace("`", ""));
            }
            else
            {
                table = false;
            }
        }

        return rows;
    }

    private static void AddRow(List<string> rows, string name)
    {
        if (name.Length > 0 && name.Any(c => c != '-'))
        {
            rows.Add(name);
        }
    }

    private int Verdict(List<(string Name, string Branch)> declared, List<string> rows, int branches)
    {
        var classes = declared.Select(c => c.Name).Distinct().Order(StringComparer.Ordinal).ToList();
        var problems = Missing(declared, classes.Except(rows))
            .Concat(rows.Distinct().Except(classes).Order(StringComparer.Ordinal).Select(Stale))
            .Concat(rows.GroupBy(row => row).Where(group => group.Count() > 1).Select(group => group.Key)
                .Order(StringComparer.Ordinal).Select(Repeated))
            .ToList();
        problems.ForEach(error.WriteLine);
        if (problems.Count > 0)
        {
            error.WriteLine(
                $"units table check failed: update the Reference class table of {document} (or the branch list) "
                + "and the unit table");
            return 1;
        }

        output.WriteLine(
            $"units table: {classes.Count} upstream classes in {branches} branch folders, "
            + "each with one row, no row without a class");
        return 0;
    }

    private IEnumerable<string> Missing(List<(string Name, string Branch)> declared, IEnumerable<string> names)
    {
        return names.Select(name =>
        {
            var branches = declared.Where(c => c.Name == name).Select(c => c.Branch).Distinct()
                .Order(StringComparer.Ordinal);
            var where = string.Join(' ', branches);
            return $"upstream class {name} ({where}) has no row in the Reference class table of {document}";
        });
    }

    private string Stale(string name)
    {
        return $"the Reference class table of {document} has a row for {name}, which no upstream file declares";
    }

    private string Repeated(string name)
    {
        return $"the Reference class table of {document} has more than one row for {name}";
    }
}

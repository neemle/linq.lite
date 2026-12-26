using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoSources
{
    private readonly List<(string File, string[] Lines)> files;

    public DemoSources(string folder)
    {
        files = Directory.GetFiles(folder, "*.cs")
            .Order(StringComparer.Ordinal)
            .Select(path => (Path.GetFileName(path), Uncommented(File.ReadAllText(path))))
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

    // The lines of a source with its comments blanked: a call named in a comment is not a call the demo makes.
    private static string[] Uncommented(string text)
    {
        var code = text.ToCharArray();
        foreach (var comment in CSharpSyntaxTree.ParseText(text).GetRoot().DescendantTrivia().Where(IsComment))
        {
            for (var at = comment.FullSpan.Start; at < comment.FullSpan.End; at++)
            {
                code[at] = char.IsControl(code[at]) ? code[at] : ' ';
            }
        }

        var whole = new string(code).ReplaceLineEndings("\n").Split('\n');
        var lines = whole.Select(line => line.TrimEnd(' ')).ToList();
        return [.. lines[^1].Length == 0 ? lines.Take(lines.Count - 1) : lines];
    }

    private static bool IsComment(SyntaxTrivia trivia)
    {
        return trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
            or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia;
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
            .SelectMany(line => Clauses(line).Concat(Regex.Matches(line, @"\.([A-Za-z]*)(?:<[^()]*>)?\(")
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

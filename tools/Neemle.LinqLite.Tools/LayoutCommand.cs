using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class LayoutCommand : ICommand
{
    private const int MaxLength = 120;

    private const int MaxTypes = 1;

    public string Name => "layout";

    public static int Execute(string root, TextWriter output)
    {
        try
        {
            return Report(root, output);
        }
        catch (ToolFailure failure)
        {
            output.WriteLine($"layout: {failure.Message}");
            return 2;
        }
    }

    public int Run(string[] args)
    {
        if (args.Length > 1)
        {
            Console.Out.WriteLine("usage: layout [repository root]");
            return 2;
        }

        return Execute(args.Length == 1 ? args[0] : RepoRoot.Find(), Console.Out);
    }

    private static int Report(string root, TextWriter output)
    {
        var sources = SourceFiles.CSharp(root);
        var others = SourceFiles.List(root, "scripts/*.sh", ".githooks", "docker/*.Dockerfile");
        SourceFiles.RequireSome(sources.Concat(others), root);
        var violations = sources.SelectMany(path => Declarations(root, path))
            .Concat(sources.Concat(others).SelectMany(path => Lengths(root, path)))
            .ToList();
        violations.ForEach(output.WriteLine);
        var verdict = violations.Count == 0 ? "ok" : $"{violations.Count} violation(s)";
        output.WriteLine($"layout: {verdict}");
        return violations.Count == 0 ? 0 : 1;
    }

    private static IEnumerable<string> Declarations(string root, string path)
    {
        var types = BoundTypes.Read(SyntaxSources.Read(root, path));
        if (types.Count > MaxTypes)
        {
            var named = string.Join(", ", types.Select(type => $"{type.Kind} {type.Name} at {type.Line}"));
            yield return $"{path}: {types.Count} bound types (limit {MaxTypes}): {named}";
        }
    }

    private static IEnumerable<string> Lengths(string root, string path)
    {
        var image = path.EndsWith(".Dockerfile", StringComparison.Ordinal);
        return File.ReadLines(Path.Combine(root, path))
            .Select((line, index) => (Number: index + 1, Length: line.EnumerateRunes().Count(), Text: line))
            .Where(line => line.Length > MaxLength && !(image && SdkStage.IsDigestPin(line.Text)))
            .Select(line => $"{path}({line.Number}): {line.Length} characters (limit {MaxLength})");
    }
}

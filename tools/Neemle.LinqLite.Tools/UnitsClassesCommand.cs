using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

// The classes of the upstream files against the rows of the Reference class table: each class has a row and each row
// has a class. The parts of a partial class count once; the containing class Enumerable needs no row.
internal sealed class UnitsClassesCommand : ICommand
{
    private const string Command = "units-classes";

    public string Name => Command;

    public static int Execute(string[] args, HttpClient http, TextWriter output, TimeSpan pause)
    {
        return UnitsReport.Execute(Command, args, output, () => Differences(args, http, pause));
    }

    public int Run(string[] args)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        return Execute(args, http, Console.Out, TimeSpan.FromSeconds(3));
    }

    private static IEnumerable<string> Differences(string[] args, HttpClient http, TimeSpan pause)
    {
        var document = args[0];
        var rows = OverrideTable.Rows(document)[1..].Select(OverrideTable.ClassName).ToHashSet();
        string[] files = [.. UpstreamSources.FilterFiles, .. UpstreamSources.JoinFiles];
        var upstream = Declared(UpstreamSources.Load(http, files, args, pause));
        var missing = upstream
            .Where(found => !rows.Contains(found.Key))
            .Select(found => $"upstream class {found.Key} ({string.Join(' ', found)}) has no row in the "
                + $"Reference class table of {document}");
        var extra = rows
            .Where(row => !upstream.Contains(row))
            .Select(row => $"the Reference class table of {document} has a row for {row}, "
                + "which no upstream file declares");
        return missing.Concat(extra);
    }

    // Each declared class name with the branches that declare it.
    private static ILookup<string, string> Declared(IReadOnlyList<(string Branch, string Path, string Text)> sources)
    {
        var found = sources.SelectMany(Classes).Distinct().ToList();
        var bare = sources.Select(source => source.Branch).Except(found.Select(entry => entry.Branch)).FirstOrDefault();
        if (bare is not null)
        {
            throw new ToolFailure($"no class declaration found in the files of {bare}");
        }

        return found.ToLookup(entry => entry.Class, entry => entry.Branch);
    }

    private static IEnumerable<(string Class, string Branch)> Classes((string Branch, string Path, string Text) source)
    {
        return SyntaxSources.Parse(source.Text, source.Path)
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Select(type => type.Identifier.ValueText)
            .Where(name => name != "Enumerable")
            .Select(name => (name, source.Branch));
    }
}

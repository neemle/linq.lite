using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class CheckPackageCommand(TextWriter? output = null, TextWriter? error = null) : ICommand
{
    private const string Analyzers = @"^analyzers/dotnet/cs/";

    private static readonly (string Pattern, string Name)[] Needed =
    [
        (Analyzers + @"Neemle\.LinqLite\.Generator\.dll$", "generator assembly under analyzers/dotnet/cs"),
        (Analyzers + @"Neemle\.LinqLite\.Emit\.dll$", "Emit assembly under analyzers/dotnet/cs"),
        (Analyzers + @"Neemle\.CSharpComposer\.dll$", "Neemle.CSharpComposer.dll under analyzers/dotnet/cs"),
        (@"^tasks/netstandard2\.0/Neemle\.LinqLite\.Build\.dll$", "build task assembly under tasks/netstandard2.0"),
        (@"^buildTransitive/Neemle\.LinqLite\.targets$", "Neemle.LinqLite.targets under buildTransitive"),
    ];

    public string Name => "check-package";

    public int Run(string[] args)
    {
        if (args.Length != 1 || !File.Exists(args[0]))
        {
            (error ?? Console.Error).WriteLine("usage: check-package <nupkg>");
            return 2;
        }

        var problems = Problems(Entries(args[0])).ToList();
        problems.ForEach((error ?? Console.Error).WriteLine);
        if (problems.Count > 0)
        {
            return 1;
        }

        (output ?? Console.Out).WriteLine($"package layout ok: {args[0]}");
        return 0;
    }

    private static List<string> Entries(string nupkg)
    {
        try
        {
            using var archive = ZipFile.OpenRead(nupkg);
            return archive.Entries.Select(entry => entry.FullName).ToList();
        }
        catch (InvalidDataException failure)
        {
            throw new ToolFailure($"check-package: {nupkg} is not a package: {failure.Message}");
        }
    }

    private static IEnumerable<string> Problems(List<string> entries)
    {
        foreach (var (pattern, name) in Needed)
        {
            if (!entries.Any(entry => Regex.IsMatch(entry, pattern)))
            {
                yield return $"missing: {name}";
            }
        }

        var props = entries.Count(entry => Regex.IsMatch(entry, @"^buildTransitive/[^/]+\.props$"));
        if (props != 1)
        {
            yield return $"expected one props file under buildTransitive, found {props}";
        }

        foreach (var folder in new[] { "lib/", "ref/" })
        {
            if (entries.Any(entry => entry.StartsWith(folder, StringComparison.Ordinal)))
            {
                yield return $"unexpected entry under {folder}";
            }
        }
    }
}

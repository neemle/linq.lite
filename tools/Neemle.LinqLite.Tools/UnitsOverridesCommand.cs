using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;

namespace Neemle.LinqLite.Tools;

// The Overrides column of the Reference class table against the override methods of the upstream files.
internal sealed class UnitsOverridesCommand : ICommand
{
    private const string Usage =
        "usage: units-overrides <document> <branch>... | units-overrides <document> --from <folder>";

    public string Name => "units-overrides";

    public static int Execute(string[] args, HttpClient http, TextWriter output, TimeSpan pause)
    {
        try
        {
            return Report(args, http, output, pause);
        }
        catch (Exception failure) when (failure is ToolFailure or IOException or UnauthorizedAccessException)
        {
            output.WriteLine($"units-overrides: {failure.Message}");
            return 2;
        }
    }

    public int Run(string[] args)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        return Execute(args, http, Console.Out, TimeSpan.FromSeconds(3));
    }

    private static int Report(string[] args, HttpClient http, TextWriter output, TimeSpan pause)
    {
        var folder = args.Length == 3 && args[1] == "--from" ? args[2] : null;
        if (args.Length < 2 || (folder is null && args.Any(arg => arg.StartsWith('-'))))
        {
            throw new ToolFailure(Usage);
        }

        var listed = OverrideTable.Read(args[0]);
        var upstream = UpstreamOverrides.Read(folder is null
            ? UpstreamSources.Fetch(http, args[1..], pause)
            : UpstreamSources.FromFolder(folder));
        var differences = Differences(listed, upstream).Order(StringComparer.Ordinal).ToList();
        differences.ForEach(output.WriteLine);
        var verdict = differences.Count == 0 ? "ok" : $"{differences.Count} difference(s) with {args[0]}";
        output.WriteLine($"units-overrides: {verdict}");
        return differences.Count == 0 ? 0 : 1;
    }

    private static IEnumerable<string> Differences(
        IReadOnlySet<(string Class, string Name)> listed, ILookup<(string Class, string Name), string> upstream)
    {
        var missing = upstream
            .Where(found => !listed.Contains(found.Key))
            .Select(found => $"{found.Key.Class}: upstream override {found.Key.Name} "
                + $"({string.Join(' ', found)}) is not in the Overrides cell");
        var extra = listed
            .Where(row => !upstream.Contains(row))
            .Select(row => $"{row.Class}: the Overrides cell names {row.Name}, an override upstream does not have");
        return missing.Concat(extra);
    }
}

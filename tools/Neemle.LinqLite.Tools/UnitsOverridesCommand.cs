using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;

namespace Neemle.LinqLite.Tools;

// The Overrides column of the Reference class table against the override methods of the upstream files.
internal sealed class UnitsOverridesCommand : ICommand
{
    private const string Command = "units-overrides";

    public string Name => Command;

    public static int Execute(string[] args, HttpClient http, TextWriter output, TimeSpan pause)
    {
        return UnitsReport.Execute(Command, args, output, () => Compare(args, http, pause));
    }

    public int Run(string[] args)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        return Execute(args, http, Console.Out, TimeSpan.FromSeconds(3));
    }

    private static IEnumerable<string> Compare(string[] args, HttpClient http, TimeSpan pause)
    {
        var listed = OverrideTable.Read(args[0]);
        var sources = UpstreamSources.Load(http, UpstreamSources.FilterFiles, args, pause);
        return Differences(listed, UpstreamOverrides.Read(sources));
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

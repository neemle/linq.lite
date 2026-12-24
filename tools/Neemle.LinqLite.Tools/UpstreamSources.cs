using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;

namespace Neemle.LinqLite.Tools;

// The upstream files per branch: fetched from the host scripts/check-units-table.sh reads, or taken from a folder
// with one subfolder of them per branch.
internal static class UpstreamSources
{
    private const string Host = "https://raw.githubusercontent.com/dotnet/runtime";

    private const string Linq = "src/libraries/System.Linq/src/System/Linq";

    public static readonly string[] FilterFiles =
    [
        "Where.cs",
        "Where.SpeedOpt.cs",
        "Where.SizeOpt.cs",
        "Select.cs",
        "Select.SpeedOpt.cs",
        "Select.SizeOpt.cs",
        "Iterator.cs",
        "Iterator.SpeedOpt.cs",
    ];

    public static readonly string[] JoinFiles =
    [
        "AppendPrepend.cs",
        "AppendPrepend.SpeedOpt.cs",
        "Concat.cs",
        "Concat.SpeedOpt.cs",
    ];

    // The arguments of a command: a document, then branch names or --from and a folder.
    public static IReadOnlyList<(string Branch, string Path, string Text)> Load(
        HttpClient http, string[] files, string[] args, TimeSpan pause)
    {
        return args is [_, "--from", var folder] ? FromFolder(folder) : Fetch(http, files, args[1..], pause);
    }

    private static List<(string Branch, string Path, string Text)> Fetch(
        HttpClient http, string[] files, string[] branches, TimeSpan pause)
    {
        return branches
            .SelectMany(branch => files.Select(file => (Branch: branch, Path: $"{Host}/{branch}/{Linq}/{file}")))
            .Select(source => (source.Branch, source.Path, Get(http, source.Path, pause)))
            .ToList();
    }

    private static List<(string Branch, string Path, string Text)> FromFolder(string folder)
    {
        var branches = Directory.GetDirectories(folder);
        if (branches.Length == 0)
        {
            throw new ToolFailure($"no branch folder in {folder}");
        }

        return branches.SelectMany(Branch).ToList();
    }

    private static IEnumerable<(string Branch, string Path, string Text)> Branch(string folder)
    {
        var files = Directory.GetFiles(folder, "*.cs");
        if (files.Length == 0)
        {
            throw new ToolFailure($"no upstream file in {folder}");
        }

        return files.Select(file => (Path.GetFileName(folder), file, File.ReadAllText(file)));
    }

    private static string Get(HttpClient http, string url, TimeSpan pause)
    {
        try
        {
            return Once(http, url);
        }
        catch (Exception first) when (first is HttpRequestException or OperationCanceledException or IOException)
        {
            Thread.Sleep(pause);
        }

        try
        {
            return Once(http, url);
        }
        catch (Exception last) when (last is HttpRequestException or OperationCanceledException or IOException)
        {
            throw new ToolFailure($"cannot fetch {url}: {last.Message}");
        }
    }

    private static string Once(HttpClient http, string url)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = http.Send(request);
        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(response.Content.ReadAsStream());
        return reader.ReadToEnd();
    }
}

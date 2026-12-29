using System;
using System.IO;
using System.Net.Http;

namespace Neemle.LinqLite.Tools;

internal sealed class UnitsTableCommand(
    Func<HttpClient>? client = null,
    ToolContext? context = null,
    TextWriter? error = null,
    TimeSpan? pause = null) : ICommand
{
    private const string Upstream = "https://raw.githubusercontent.com/dotnet/runtime";

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(3);

    public string Name => "check-units-table";

    public int Run(string[] args)
    {
        var tool = context ?? ToolContext.Process;
        var errors = error ?? Console.Error;
        var document = Set(tool, "UNITS_DOC") ?? Path.Join(RepoRoot.Find(), "docs", "units.md");
        var check = new UnitsTableCheck(document, tool.Output, errors);
        var local = Set(tool, "UPSTREAM_DIR");
        if (local is not null)
        {
            return check.Run(local);
        }

        if (args.Length == 0)
        {
            errors.WriteLine("usage: check-units-table <branch>... (or UPSTREAM_DIR)");
            return 2;
        }

        var files = Set(tool, "UPSTREAM_FILES")?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Fetched(args, check, Set(tool, "UPSTREAM_BASE") ?? Upstream, files);
    }

    private static string? Set(ToolContext tool, string name)
    {
        var value = tool.Variable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private int Fetched(string[] branches, UnitsTableCheck check, string baseUrl, string[]? files)
    {
        var scratch = Directory.CreateTempSubdirectory("units-table").FullName;
        try
        {
            using var http = client is null ? new HttpClient { Timeout = TimeSpan.FromSeconds(60) } : client();
            new UpstreamDownload(http, baseUrl, pause ?? Pause, files).Fetch(branches, scratch);
            return check.Run(scratch);
        }
        catch (Exception failure) when (failure is HttpRequestException or InvalidDataException)
        {
            (error ?? Console.Error).WriteLine(failure.Message);
            return 2;
        }
        finally
        {
            Directory.Delete(scratch, true);
        }
    }
}

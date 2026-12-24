using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;

namespace Neemle.LinqLite.Tools;

internal sealed class ChannelsCommand(
    Func<HttpClient>? client = null,
    ToolContext? context = null,
    TextWriter? error = null,
    TimeSpan? pause = null) : ICommand
{
    private const int Attempts = 4;

    private const string Branches = "branches";

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    public string Name => "channels";

    public int Run(string[] args)
    {
        if (args is not ([] or [Branches]))
        {
            (error ?? Console.Error).WriteLine("usage: channels [branches]");
            return 2;
        }

        try
        {
            var sdks = Sdks();
            Print(args.Length == 0 ? $"sdks={JsonSerializer.Serialize(sdks)}" : $"legs={Legs(sdks)}");
            return 0;
        }
        catch (Exception failure) when (IsOfTheDownload(failure))
        {
            (error ?? Console.Error).WriteLine($"channels: {failure.Message}");
            return 2;
        }
    }

    private static bool IsOfTheDownload(Exception failure) => failure
        is HttpRequestException or FormatException or JsonException or IOException or OperationCanceledException;

    private static string Legs(string[] sdks)
    {
        return JsonSerializer.Serialize(sdks
            .Select(sdk => new { branch = $"release/{sdk[..^2]}", sdk })
            .Append(new { branch = "main", sdk = sdks[^1] }));
    }

    private string[] Sdks()
    {
        using var http = client is null ? new HttpClient { Timeout = TimeSpan.FromSeconds(60) } : client();
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return ReleaseIndex.CiChannels(http).Select(channel => channel + ".x").ToArray();
            }
            catch (HttpRequestException) when (attempt < Attempts)
            {
                Thread.Sleep(pause ?? Pause);
            }
        }
    }

    private void Print(string line)
    {
        var tool = context ?? ToolContext.Process;
        tool.Output.WriteLine(line);
        var outputs = tool.Variable("GITHUB_OUTPUT");
        if (!string.IsNullOrEmpty(outputs))
        {
            File.AppendAllText(outputs, line + "\n");
        }
    }
}

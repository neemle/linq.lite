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

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(2);

    public string Name => "channels";

    public int Run(string[] args)
    {
        if (args.Length != 0)
        {
            (error ?? Console.Error).WriteLine("usage: channels");
            return 2;
        }

        try
        {
            Print(Matrix());
            return 0;
        }
        catch (Exception failure) when (failure is HttpRequestException or FormatException or JsonException
            or IOException or OperationCanceledException)
        {
            (error ?? Console.Error).WriteLine($"channels: {failure.Message}");
            return 2;
        }
    }

    private string Matrix()
    {
        using var http = client is null ? new HttpClient { Timeout = TimeSpan.FromSeconds(60) } : client();
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var channels = ReleaseIndex.CiChannels(http).Select(channel => channel + ".x");
                return JsonSerializer.Serialize(channels);
            }
            catch (HttpRequestException) when (attempt < Attempts)
            {
                Thread.Sleep(pause ?? Pause);
            }
        }
    }

    private void Print(string matrix)
    {
        var tool = context ?? ToolContext.Process;
        tool.Output.WriteLine($"sdks={matrix}");
        var outputs = tool.Variable("GITHUB_OUTPUT");
        if (!string.IsNullOrEmpty(outputs))
        {
            File.AppendAllText(outputs, $"sdks={matrix}\n");
        }
    }
}

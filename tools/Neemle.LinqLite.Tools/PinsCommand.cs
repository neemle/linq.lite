using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal sealed class PinsCommand : ICommand
{
    public string Name => "pins";

    public static int Execute(string[] args, string root, HttpClient http, TextWriter output)
    {
        if (!IsKnown(args))
        {
            output.WriteLine("usage: pins <check|refresh>");
            return 2;
        }

        try
        {
            return Dispatch(args[0], root, http, output);
        }
        catch (Exception failure) when (IsReadFailure(failure))
        {
            output.WriteLine($"pins {args[0]}: {failure.Message}");
            return 2;
        }
    }

    public int Run(string[] args)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        return Execute(args, RepoRoot.Find(), http, Console.Out);
    }

    private static bool IsKnown(string[] args)
    {
        return args.Length == 1 && args[0] is "check" or "refresh";
    }

    private static bool IsReadFailure(Exception failure)
    {
        return failure is HttpRequestException or FormatException or JsonException or IOException
            or OperationCanceledException or KeyNotFoundException;
    }

    private static int Dispatch(string subcommand, string root, HttpClient http, TextWriter output)
    {
        var lines = DockerfileStages.ReadLines(root);
        var registry = new PinsRegistry(http);
        return subcommand == "check"
            ? Check(DockerfileStages.Stages(lines), root, http, registry, output)
            : Refresh(root, lines, registry, output);
    }

    private static int Check(SdkStage[] stages, string root, HttpClient http, PinsRegistry registry, TextWriter output)
    {
        var stageCheck = new StageCheck(registry);
        var problems = stages.SelectMany(stageCheck.Problems)
            .Concat(ChannelCheck.Missing(stages, ReleaseIndex.CiChannels(http)))
            .Concat(FloorCheck.Problems(stages, FloorCheck.Read(root)))
            .ToList();
        problems.ForEach(output.WriteLine);
        output.WriteLine(problems.Count == 0 ? "pins check: ok" : "pins check: a pin is missing or stale");
        return problems.Count == 0 ? 0 : 1;
    }

    private static int Refresh(string root, string[] lines, PinsRegistry registry, TextWriter output)
    {
        var refresh = new StageRefresh(registry, output);
        DockerfileStages.WriteLines(root, DockerfileStages.Replace(lines, refresh.Run));
        return 0;
    }
}

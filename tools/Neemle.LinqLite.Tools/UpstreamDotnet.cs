using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace Neemle.LinqLite.Tools;

internal sealed class UpstreamDotnet(string work, string version, Func<UpstreamStep, ProcessResult> run)
{
    public const string Off = "off";

    public const string On = "on";

    private const string Results = "tests.trx";

    private const string Filter = "category!=OuterLoop&category!=failing";

    private static readonly TimeSpan BuildLimit = TimeSpan.FromMinutes(20);

    private static readonly TimeSpan TestLimit = TimeSpan.FromMinutes(30);

    private static readonly TimeSpan SessionLimit = TimeSpan.FromMinutes(28);

    private readonly Dictionary<string, string> variables = new()
    {
        ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
        ["DOTNET_CLI_UI_LANGUAGE"] = "en",
        ["DOTNET_NOLOGO"] = "1",
        ["MSBUILDDISABLENODEREUSE"] = "1",
        ["NUGET_PACKAGES"] = Path.Join(work, "packages"),
    };

    public string Report => Path.Join(work, On, "report.sarif");

    public string Generated => Path.Join(work, On, "gen");

    public string Sdk()
    {
        var result = Run(["--version"], BuildLimit);
        return result.ExitCode == 0
            ? result.Output.Trim()
            : throw new ToolFailure($"dotnet --version failed: {result.Errors.Trim().Safe()}");
    }

    public ProcessResult Build(string mode)
    {
        Directory.CreateDirectory(Path.Join(work, mode));
        string[] report = mode == On ? [$"-p:UpstreamReport={Report}"] : [];
        return Run(["build", UpstreamProjects.TestsFile, .. Common(mode), "-nodeReuse:false", .. report], BuildLimit);
    }

    public UpstreamRun Test(string mode)
    {
        var folder = Path.Join(work, mode);
        string[] results = ["--logger", $"trx;LogFileName={Results}", "--results-directory", folder];
        string[] limit = ["--", $"RunConfiguration.TestSessionTimeout={(int)SessionLimit.TotalMilliseconds}"];
        var result = Run(
            [
                "test", UpstreamProjects.TestsFile, "--no-build", .. Common(mode), .. results,
                "--filter", Filter, .. limit,
            ],
            TestLimit);
        return new UpstreamRun(Cases(Path.Join(folder, Results)), UpstreamRun.CutOf(result));
    }

    private static IReadOnlyList<TrxCase> Cases(string path)
    {
        try
        {
            return File.Exists(path) ? TrxReader.Read(path).Cases : [];
        }
        catch (XmlException)
        {
            return [];
        }
    }

    private string[] Common(string mode)
    {
        return
        [
            "-c", "Release", "--artifacts-path", Path.Join(work, mode, "artifacts"),
            "-p:UseSharedCompilation=false",
            $"-p:LinqLitePackageVersion={version}",
            $"-p:LinqLiteEnabled={(mode == On ? "true" : "false")}",
        ];
    }

    private ProcessResult Run(string[] arguments, TimeSpan limit)
    {
        return run(new UpstreamStep("dotnet", arguments, Path.Join(work, UpstreamGlue.Folder), variables, limit));
    }
}

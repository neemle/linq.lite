using System;
using System.Collections.Generic;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class UpstreamDotnet(string work, string version, Func<UpstreamStep, ProcessResult> run)
{
    public const string Off = "off";

    public const string On = "on";

    private static readonly TimeSpan BuildLimit = TimeSpan.FromMinutes(20);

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

    public ProcessResult Build(string mode)
    {
        Directory.CreateDirectory(Path.Join(work, mode));
        string[] report = mode == On ? [$"-p:UpstreamReport={Report}"] : [];
        return Run(["build", UpstreamProjects.TestsFile, .. Common(mode), "-nodeReuse:false", .. report], BuildLimit);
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

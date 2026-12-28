using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class OracleRunFixture
{
    public string Root { get; } = Directory.CreateTempSubdirectory("oracle-test").FullName;

    public string Work { get; } = Directory.CreateTempSubdirectory("oracle-work").FullName;

    public string Generator { get; set; } = "coverage: all\nmode: exhaustive\nrefused Distinct Select.Distinct - 1\n"
        + "3 3 2 1 2\n";

    public string Report { get; set; } = """
        "ruleId": "LQL0001",
        "message": "Intercepted Where.Count",
        "ruleId": "LQL0001",
        "message": "Intercepted Sum",
        "ruleId": "LQL0002",
        "message": "Refused [Distinct] Select.Distinct",
        """;

    public string Off { get; set; } = "a\t1\nb\t2\n";

    public string On { get; set; } = "a\t1\nb\t2\n";

    public string Switch { get; set; } = "System.Linq.Enumerable.IsSizeOptimized=False\n";

    public string CompactSwitch { get; set; } = "System.Linq.Enumerable.IsSizeOptimized=True\n";

    public string? CompactOn { get; set; }

    public int RunExit { get; set; }

    public int Interceptors { get; set; } = 3;

    public int GeneratorExit { get; set; }

    public List<ProcessCall> Calls { get; } = [];

    public OracleRunFixture()
    {
        DemoReportFixture.Write(Root, "artifacts/Neemle.LinqLite.1.0.0.nupkg", "");
        DemoReportFixture.Write(
            Root, "src/Package/Package.csproj", "<VersionPrefix>1.0.0</VersionPrefix><VersionSuffix></VersionSuffix>");
    }

    public ProcessResult Run(ProcessCall call)
    {
        Calls.Add(call);
        if (call.Arguments[0] == "run")
        {
            return new ProcessResult(GeneratorExit, Generator, "");
        }

        if (call.Arguments[0] == "build")
        {
            Built(call.Arguments);
            return new ProcessResult(0, "", "");
        }

        var knobs = Path.ChangeExtension(call.Arguments[0], ".runtimeconfig.json");
        var compact = File.ReadAllText(knobs).Contains("IsSizeOptimized\": true", StringComparison.Ordinal);
        var on = call.Arguments[0].Contains(Path.Join("on", "bin"), StringComparison.Ordinal);
        File.WriteAllText(call.OutputFile!, !on ? Off : compact ? CompactOn ?? On : On);
        return new ProcessResult(RunExit, "", compact ? CompactSwitch : Switch);
    }

    private void Built(IReadOnlyList<string> arguments)
    {
        var bin = arguments[arguments.ToList().IndexOf("-o") + 1];
        var target = Path.GetDirectoryName(bin)!;
        DemoReportFixture.Write(bin, "Run.dll", "");
        DemoReportFixture.Write(
            bin,
            "Run.runtimeconfig.json",
            "{ \"configProperties\": { \"System.Linq.Enumerable.IsSizeOptimized\": false } }");
        if (arguments.Contains("-p:LinqLiteEnabled=true"))
        {
            DemoReportFixture.Write(
                target, "gen/a.cs", string.Concat(Enumerable.Repeat("[InterceptsLocation(1)]\n", Interceptors)));
            DemoReportFixture.Write(target, "report.sarif", Report);
        }
    }
}

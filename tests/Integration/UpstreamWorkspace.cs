// A repository, a work folder and a runner that answers for git and dotnet, for the upstream-linq command.
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class UpstreamWorkspace : IDisposable
{
    public const string RuntimeSha = "1111111111111111111111111111111111111111";

    public const string ArcadeSha = "2222222222222222222222222222222222222222";

    public const string RepositorySha = "3333333333333333333333333333333333333333";

    private const string Tests = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <Compile Include="WhereTests.cs" />
            <Compile Include="$(CommonTestPath)System\Linq\SkipTakeData.cs" Link="Common\SkipTakeData.cs" />
          </ItemGroup>
        </Project>
        """;

    private const string Utilities = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <Compile Include="System\AssertExtensions.cs" />
            <Compile Include="$(CoreLibSharedDir)System\Shared.cs" />
          </ItemGroup>
        </Project>
        """;

    private const string Report = """
        {"runs":[{"results":[{"ruleId":"LQL0003","properties":{"customProperties":{
        "Chains":"10","Intercepted":"4","Refused":"6","Reason.NoTerminal":"5","Reason.QuerySyntax":"1"}}}]}]}
        """;

    private const string ReportProperty = "-p:UpstreamReport=";

    private readonly string folder = Directory.CreateTempSubdirectory("linqlite-upstream-").FullName;

    private readonly StringWriter output = new();

    public UpstreamWorkspace(string prefix = "7.8.9", string suffix = "rc.1")
    {
        PackageVersion = suffix.Length == 0 ? prefix : prefix + "-" + suffix;
        Directory.CreateDirectory(Path.Join(Root, "artifacts"));
        foreach (var name in new[] { "global.json", "Directory.Packages.props" })
        {
            File.Copy(Path.Join(RepoRoot.Find(), name), Path.Join(Root, name));
        }

        Write(Path.Join(Root, "src", "Package", "Package.csproj"), "<Project><PropertyGroup><VersionPrefix>"
            + prefix + "</VersionPrefix><VersionSuffix>" + suffix + "</VersionSuffix></PropertyGroup></Project>");
        File.WriteAllText(Package, "");
    }

    public string Root => Path.Join(folder, "repository");

    public string Work => Path.Join(folder, "work");

    public string Given => Path.Join(folder, "given");

    public string Glue => Path.Join(Work, "glue");

    public string Package => Path.Join(Root, "artifacts", "Neemle.LinqLite." + PackageVersion + ".nupkg");

    public string PackageVersion { get; }

    public string Output => output.ToString();

    public List<UpstreamStep> Steps { get; } = [];

    public Dictionary<string, TrxCase[]> Results { get; } = new()
    {
        ["off"] = [new("N.C.A", TimeSpan.FromSeconds(1), TrxCase.Passed)],
        ["on"] = [new("N.C.A", TimeSpan.FromSeconds(1), TrxCase.Passed)],
    };

    public Dictionary<string, string> Variables { get; } = [];

    public Func<UpstreamStep, ProcessResult?> Answer { get; set; } = _ => null;

    public static void WriteTree(string directory)
    {
        var libraries = Path.Join(directory, "runtime", "src", "libraries");
        Write(Path.Join(libraries, "System.Linq", "tests", "System.Linq.Tests.csproj"), Tests);
        Write(Path.Join(libraries, "Common", "tests", "TestUtilities", "TestUtilities.csproj"), Utilities);
        Directory.CreateDirectory(Path.Join(directory, "arcade"));
    }

    public int Run(string branch) => Run([branch, Work]);

    public int Run(string[] args)
    {
        var context = new ToolContext(output, name => Variables.GetValueOrDefault(name));
        return UpstreamLinqCommand.Execute(args, Root, context, Step);
    }

    public void WriteReport()
    {
        Write(Path.Join(Work, "on", "report.sarif"), Report);
    }

    public void Dispose()
    {
        output.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private ProcessResult Step(UpstreamStep step)
    {
        Steps.Add(step);
        return Answer(step) ?? Default(step);
    }

    private ProcessResult Default(UpstreamStep step) => step.File == "git" ? Git(step) : Dotnet(step);

    private ProcessResult Dotnet(UpstreamStep step)
    {
        if (step.Arguments.Any(argument => argument.StartsWith(ReportProperty, StringComparison.Ordinal)))
        {
            WriteReport();
        }

        foreach (var folder in step.Arguments.SkipWhile(argument => argument != "--results-directory").Skip(1).Take(1))
        {
            WriteResults(folder);
        }

        return new ProcessResult(0, step.Arguments[0] == "--version" ? "10.0.405\n" : "", "");
    }

    private void WriteResults(string directory)
    {
        if (Results.TryGetValue(Path.GetFileName(directory), out var cases))
        {
            TrxFixture.Write(directory, "tests.trx", cases);
        }
    }

    private ProcessResult Git(UpstreamStep step)
    {
        if (step.Arguments[0] == "clone")
        {
            WriteTree(Work);
        }

        var fetched = step.Arguments.Contains("runtime") ? RuntimeSha : ArcadeSha;
        var sha = step.Directory == Root ? RepositorySha : fetched;
        return new ProcessResult(0, step.Arguments.Contains("rev-parse") ? sha + "\n" : "", "");
    }
}

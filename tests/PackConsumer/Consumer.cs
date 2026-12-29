// A consumer outside the repository: its files, the candidate's feed and the channel's global.json.
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

internal sealed class Consumer : IDisposable
{
    public const string App = "app/App.csproj";
    public const string Library = "lib/Lib.csproj";

    private static readonly TimeSpan Deadline = TimeSpan.FromMinutes(10);

    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{FRAMEWORK}</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
            <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
            <CompilerGeneratedFilesOutputPath>$(BaseIntermediateOutputPath)generated</CompilerGeneratedFilesOutputPath>
            {PROPERTIES}
          </PropertyGroup>
          <ItemGroup>
            {ITEMS}
          </ItemGroup>
        </Project>
        """;

    private const string Config = """
        <configuration>
          <packageSources>
            <clear />
            <add key="feed" value="{FEED}" />
            <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
          </packageSources>
          <fallbackPackageFolders><clear /></fallbackPackageFolders>
          <disabledPackageSources><clear /></disabledPackageSources>
          <packageSourceMapping>
            <clear />
            <packageSource key="feed"><package pattern="{ID}" /></packageSource>
            <packageSource key="nuget.org"><package pattern="*" /></packageSource>
          </packageSourceMapping>
        </configuration>
        """;

    private readonly Candidate candidate;

    public Consumer(Candidate candidate)
    {
        this.candidate = candidate;
        Write("nuget.config", Config.Replace("{FEED}", candidate.Feed).Replace("{ID}", candidate.Id));
        File.Copy(Path.Join(RepoRoot.Find(), "global.json"), Path.Join(Root, "global.json"));
    }

    public string Root { get; } = Directory.CreateTempSubdirectory("linqlite-packconsumer-").FullName;

    public string Reference =>
        "<PackageReference Include=\"" + candidate.Id + "\" Version=\"[" + candidate.Version + "]\" />";

    public void Write(string path, string text)
    {
        var file = Path.Join(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    public void WriteProject(string path, string properties, string items) =>
        Write(path, Project
            .Replace("{FRAMEWORK}", "net" + Environment.Version.Major + ".0")
            .Replace("{PROPERTIES}", properties)
            .Replace("{ITEMS}", items));

    // An executable of one source file that references the package.
    public void WriteApp(string program, string properties = "")
    {
        WriteProject(App, "<OutputType>Exe</OutputType>" + properties, Reference);
        Write("app/Program.cs", program);
    }

    public string Dotnet(params string[] arguments)
    {
        var start = ChildProcess.Dotnet(Root, arguments);
        start.Environment["NUGET_PACKAGES"] = candidate.Packages;
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        var result = ChildProcess.Run(start, Deadline);
        Assert.True(result.ExitCode == 0, string.Join(' ', arguments) + Environment.NewLine + result.Text);
        return result.Text;
    }

    // Restores, builds or publishes with no warning at all, from the candidate and nothing else.
    public string Compile(string verb, string project, params string[] options)
    {
        var log = Dotnet([verb, project, "-nodeReuse:false", "-tl:off", "-clp:Summary", .. options]);
        Assert.Contains("0 Warning(s)", log.Split('\n').Select(line => line.Trim()));
        Assert.DoesNotContain("CS8032", log, StringComparison.Ordinal);
        Assert.DoesNotContain("AD0001", log, StringComparison.Ordinal);
        Assert.Equal(candidate.Sha256, Candidate.Hash(candidate.RestoredFile));
        return log;
    }

    public string Build(string project, params string[] options) =>
        Compile("build", project, ["-p:UseSharedCompilation=false", .. options]);

    // The program of a built project: what it prints.
    public string Run(string project)
    {
        var name = Path.GetFileNameWithoutExtension(project) + ".dll";
        var dll = Directory.EnumerateFiles(Folder(project, "bin"), name, SearchOption.AllDirectories).Single();
        AssertNoBuildAssembly(Folder(project, "bin"));
        return Dotnet(dll);
    }

    // The source files the package's generator wrote for this project.
    public int Generated(string project, string output = "generated")
    {
        var folders = candidate.BuildAssemblies
            .Select(name => Path.Join(Folder(project, "obj"), output, Path.GetFileNameWithoutExtension(name)))
            .Where(Directory.Exists);
        return folders.Sum(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Count());
    }

    public string Folder(string project, string child) => Path.Join(Root, Path.GetDirectoryName(project), child);

    public void AssertNoBuildAssembly(string output)
    {
        var files = Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).ToList();
        var manifests = files.Where(file => file.EndsWith(".deps.json", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(manifests);
        Assert.NotEmpty(candidate.BuildAssemblies);
        foreach (var name in candidate.BuildAssemblies)
        {
            Assert.DoesNotContain(files, file => Path.GetFileName(file) == name);
            Assert.All(manifests, manifest =>
                Assert.DoesNotContain(name, File.ReadAllText(manifest), StringComparison.Ordinal));
        }
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}

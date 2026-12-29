// Builds and runs a real consumer project that imports the package props and loads the generator as an analyzer.
// The targets are read from the source tree, so the task they load is the one built beside the tests.
using System.Diagnostics;
using System.Text;
using LinqLite.Generator;

namespace LinqLite.Integration.Tests;

internal static class ConsumerBuild
{
    // CI sets it. Without it every build starts a compiler of its own and leaves no process behind.
    private const string SharedCompilerVariable = "LINQLITE_SHARED_COMPILER";

    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <Import Project="{PROPS}" />
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <ConsumerFramework Condition="'$(ConsumerFramework)' == ''">{TFM}</ConsumerFramework>
            <TargetFramework>$(ConsumerFramework)</TargetFramework>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
            <UseAppHost>false</UseAppHost>
            <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
            <CompilerGeneratedFilesOutputPath>generated</CompilerGeneratedFilesOutputPath>
            <ErrorLog>$(MSBuildProjectDirectory)/build.sarif</ErrorLog>
            <LinqLiteBuildAssembly>{BIN}Neemle.LinqLite.Build.dll</LinqLiteBuildAssembly>
          </PropertyGroup>
          <Import Project="Body.props" Condition="Exists('Body.props')" />
          <ItemGroup Condition="'$(ReportOn)' != 'false'">
            <GlobalAnalyzerConfigFiles Include="report.globalconfig" />
          </ItemGroup>
          <ItemGroup>
            <Analyzer Include="{BIN}Neemle.LinqLite.Generator.dll" />
            <Analyzer Include="{BIN}Neemle.LinqLite.Emit.dll" />
            <Analyzer Include="{BIN}Neemle.CSharpComposer.dll" />
          </ItemGroup>
          <Import Project="{TARGETS}" />
        </Project>
        """;

    private static readonly string ReportConfig = string.Join(
        Environment.NewLine,
        ["is_global = true", .. new[] { ReportDescriptors.InterceptedId, ReportDescriptors.RefusedId,
            ReportDescriptors.SummaryId }.Select(id => "dotnet_diagnostic." + id + ".severity = suggestion")]);

    private static string SharedCompiler =>
        Environment.GetEnvironmentVariable(SharedCompilerVariable) == "1" ? "true" : "false";

    public static ConsumerResult Run(string program, params string[] msbuildProperties) =>
        RunWith(program, string.Empty, string.Empty, msbuildProperties);

    public static ConsumerResult RunWith(string program, string file, string text, params string[] msbuildProperties) =>
        Build(new Dictionary<string, string> { ["Program.cs"] = program }, (file, text), msbuildProperties);

    public static ConsumerResult Run(IReadOnlyDictionary<string, string> files, params string[] msbuildProperties) =>
        Build(files, (string.Empty, string.Empty), msbuildProperties);

    private static ConsumerResult Build(
        IReadOnlyDictionary<string, string> files,
        (string File, string Text) appended,
        string[] msbuildProperties)
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-consumer-").FullName;
        try
        {
            Write(directory, files);
            if (appended.File.Length > 0)
            {
                File.AppendAllText(Path.Join(directory, appended.File), appended.Text);
            }

            var build = Dotnet(directory, ["build", "Consumer.csproj", "-nologo", "-nodeReuse:false",
                "-p:UseSharedCompilation=" + SharedCompiler, .. msbuildProperties]);
            if (build.ExitCode != 0)
            {
                return new ConsumerResult(build.ExitCode, build.Text, string.Empty, [], ReadErrorLog(directory));
            }

            var dll = Directory.EnumerateFiles(Path.Join(directory, "bin"), "Consumer.dll",
                SearchOption.AllDirectories).Single();
            var run = Dotnet(directory, [dll]);
            var generated = Directory.Exists(Path.Join(directory, "generated"))
                ? Directory.EnumerateFiles(Path.Join(directory, "generated"), "*.cs",
                    SearchOption.AllDirectories).Select(File.ReadAllText).ToList()
                : [];
            return new ConsumerResult(run.ExitCode, build.Text, run.Text, generated, ReadErrorLog(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void Write(string directory, IReadOnlyDictionary<string, string> files)
    {
        var package = Path.Join(RepoRoot.Find(), "src", "Package", "buildTransitive", "Neemle.LinqLite");
        File.WriteAllText(Path.Join(directory, "Consumer.csproj"), Project
            .Replace("{PROPS}", package + ".props")
            .Replace("{TARGETS}", package + ".targets")
            .Replace("{TFM}", "net" + Environment.Version.Major + ".0")
            .Replace("{BIN}", AppContext.BaseDirectory));
        foreach (var (name, text) in files)
        {
            var path = Path.Join(directory, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        File.WriteAllText(Path.Join(directory, "report.globalconfig"), ReportConfig);
        File.Copy(Path.Join(RepoRoot.Find(), "global.json"), Path.Join(directory, "global.json"));
    }

    private static string ReadErrorLog(string directory)
    {
        var path = Path.Join(directory, "build.sarif");
        return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
    }

    private static (int ExitCode, string Text) Dotnet(string directory, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        using var process = Process.Start(start)!;
        var text = new StringBuilder();
        process.OutputDataReceived += (_, e) => Append(text, e.Data);
        process.ErrorDataReceived += (_, e) => Append(text, e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        return (process.ExitCode, text.ToString());
    }

    private static void Append(StringBuilder text, string? line)
    {
        if (line is not null)
        {
            lock (text)
            {
                text.AppendLine(line);
            }
        }
    }
}

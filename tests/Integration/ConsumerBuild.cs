// Builds and runs a real consumer project that imports the package props and loads the generator as an analyzer.
using System.Diagnostics;
using System.Text;
using LinqLite.Generator;

namespace LinqLite.Integration.Tests;

internal static class ConsumerBuild
{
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
          </PropertyGroup>
          <ItemGroup Condition="'$(ReportOn)' != 'false'">
            <GlobalAnalyzerConfigFiles Include="report.globalconfig" />
          </ItemGroup>
          <ItemGroup>
            <Analyzer Include="{BIN}Generator.dll" />
            <Analyzer Include="{BIN}Emit.dll" />
            <Analyzer Include="{BIN}Neemle.CSharpComposer.dll" />
          </ItemGroup>
        </Project>
        """;

    private static readonly string ReportConfig = string.Join(
        Environment.NewLine,
        ["is_global = true", .. new[] { ReportDescriptors.InterceptedId, ReportDescriptors.RefusedId,
            ReportDescriptors.SummaryId }.Select(id => "dotnet_diagnostic." + id + ".severity = suggestion")]);

    public static ConsumerResult Run(string program, params string[] msbuildProperties) =>
        RunWith(program, string.Empty, string.Empty, msbuildProperties);

    public static ConsumerResult RunWith(string program, string file, string text, params string[] msbuildProperties)
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-consumer-").FullName;
        try
        {
            Write(directory, program);
            if (file.Length > 0)
            {
                File.AppendAllText(Path.Join(directory, file), text);
            }

            var build = Dotnet(directory, ["build", "Consumer.csproj", "-nologo", "-nodeReuse:false",
                "-p:UseSharedCompilation=false", .. msbuildProperties]);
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

    private static void Write(string directory, string program)
    {
        File.WriteAllText(Path.Join(directory, "Consumer.csproj"), Project
            .Replace("{PROPS}", Path.Join(RepoRoot.Find(), "src", "Package", "buildTransitive",
                "Neemle.LinqLite.props"))
            .Replace("{TFM}", "net" + Environment.Version.Major + ".0")
            .Replace("{BIN}", AppContext.BaseDirectory));
        File.WriteAllText(Path.Join(directory, "Program.cs"), program);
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

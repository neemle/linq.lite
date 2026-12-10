// Builds and runs a real consumer project that imports the package props and loads the generator as an analyzer.
using System.Diagnostics;
using System.Text;

namespace LinqLite.Integration.Tests;

internal sealed record ConsumerResult(int ExitCode, string BuildLog, string Output, IReadOnlyList<string> GeneratedFiles);

internal static class ConsumerBuild
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <Import Project="{PROPS}" />
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>{TFM}</TargetFramework>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
            <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
            <UseAppHost>false</UseAppHost>
            <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
            <CompilerGeneratedFilesOutputPath>generated</CompilerGeneratedFilesOutputPath>
          </PropertyGroup>
          <ItemGroup>
            <Analyzer Include="{BIN}Generator.dll" />
            <Analyzer Include="{BIN}Emit.dll" />
            <Analyzer Include="{BIN}Neemle.CSharpComposer.dll" />
          </ItemGroup>
        </Project>
        """;

    public static ConsumerResult Run(string program, params string[] msbuildProperties)
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-consumer-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "Consumer.csproj"), Project
                .Replace("{PROPS}", Path.Combine(RepoRoot.Find(), "src", "Package", "buildTransitive", "Neemle.LinqLite.props"))
                .Replace("{TFM}", "net" + Environment.Version.Major + ".0")
                .Replace("{BIN}", AppContext.BaseDirectory));
            File.WriteAllText(Path.Combine(directory, "Program.cs"), program);
            File.Copy(Path.Combine(RepoRoot.Find(), "global.json"), Path.Combine(directory, "global.json"));
            var build = Dotnet(directory, ["build", "Consumer.csproj", "-nologo", "-nodeReuse:false", "-p:UseSharedCompilation=false", .. msbuildProperties]);
            if (build.ExitCode != 0)
            {
                return new ConsumerResult(build.ExitCode, build.Text, string.Empty, []);
            }

            var dll = Directory.EnumerateFiles(Path.Combine(directory, "bin"), "Consumer.dll", SearchOption.AllDirectories).Single();
            var run = Dotnet(directory, [dll]);
            var generated = Directory.Exists(Path.Combine(directory, "generated"))
                ? Directory.EnumerateFiles(Path.Combine(directory, "generated"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText).ToList()
                : [];
            return new ConsumerResult(run.ExitCode, build.Text, run.Text, generated);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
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

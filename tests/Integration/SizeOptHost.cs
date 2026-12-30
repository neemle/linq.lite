// Runs a program in a process of its own under the size-optimised System.Linq, without and with the generator.
using System.Runtime.InteropServices;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class SizeOptHost
{
    private static readonly string Running = RuntimeInformation.FrameworkDescription.Split(' ')[^1];

    // The program prints whether the switch is on as its first line.
    public static void AssertSame(string source, IReadOnlyDictionary<string, string>? properties = null) =>
        Compare(source, properties is null ? Harness.Generate([source]) : Harness.Generate(source, properties), true);

    // The same of an optimised build, whose generated code is not that of an unoptimised one, with the switch as given.
    public static void AssertSameOptimised(string source, bool compact) =>
        Compare(source, Harness.Generate(source, OptimizationLevel.Release), compact);

    private static void Compare(string source, GeneratedRun generated, bool compact)
    {
        var folder = Directory.CreateTempSubdirectory("linqlite-compact-").FullName;
        try
        {
            var classic = Run(Path.Join(folder, "off"), Harness.Compiled([source]), compact);

            Assert.NotEmpty(generated.Sources);
            Assert.StartsWith(compact ? "True" : "False", classic, StringComparison.Ordinal);
            Assert.Equal(classic, Run(Path.Join(folder, "on"), generated, compact));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string Knobs(bool compact) => $$"""
        {"runtimeOptions":{"tfm":"net{{Environment.Version.Major}}.0",
        "framework":{"name":"Microsoft.NETCore.App","version":"{{Running}}"},
        "configProperties":{"System.Linq.Enumerable.IsSizeOptimized":{{(compact ? "true" : "false")}} } } }
        """;

    private static string Run(string folder, GeneratedRun run, bool compact)
    {
        Directory.CreateDirectory(folder);
        var program = Path.Join(folder, "HarnessProgram.dll");
        using (var image = File.Create(program))
        {
            var emitted = run.Output
                .WithOptions(run.Output.Options.WithOutputKind(OutputKind.ConsoleApplication)).Emit(image);
            Assert.True(emitted.Success, string.Join(Environment.NewLine, emitted.Diagnostics));
        }

        File.WriteAllText(Path.Join(folder, "HarnessProgram.runtimeconfig.json"), Knobs(compact));
        var (exit, output, text) = ChildProcess.Run(
            ChildProcess.Dotnet(folder, [program]), TimeSpan.FromMinutes(2));
        Assert.True(exit == 0, text);
        return output;
    }
}

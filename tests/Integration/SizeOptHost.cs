// Runs a program in a process of its own under the size-optimised System.Linq, without and with the generator.
using System.Runtime.InteropServices;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class SizeOptHost
{
    // The program is compiled against the running runtime's assemblies, so it asks for that runtime, previews too.
    private static readonly string Knobs = $$$$"""
        {"runtimeOptions":{"tfm":"net{{{{Environment.Version.Major}}}}.0",
        "framework":{"name":"Microsoft.NETCore.App","version":"{{{{Running}}}}"},
        "configProperties":{"System.Linq.Enumerable.IsSizeOptimized":true}}}
        """;

    // The last word of ".NET 11.0.0-preview.1" is the version a preview runtime is found by; "11.0.0" is not.
    private static string Running => RuntimeInformation.FrameworkDescription.Split(' ')[^1];

    // The program prints whether the switch is on as its first line.
    public static void AssertSame(string source, IReadOnlyDictionary<string, string>? properties = null)
    {
        var folder = Directory.CreateTempSubdirectory("linqlite-compact-").FullName;
        try
        {
            var classic = Run(Path.Join(folder, "off"), Harness.Compiled([source]));
            var generated = properties is null
                ? Harness.Generate([source])
                : Harness.Generate(source, properties);

            Assert.NotEmpty(generated.Sources);
            Assert.StartsWith("True", classic, StringComparison.Ordinal);
            Assert.Equal(classic, Run(Path.Join(folder, "on"), generated));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string Run(string folder, GeneratedRun run)
    {
        Directory.CreateDirectory(folder);
        var program = Path.Join(folder, "HarnessProgram.dll");
        using (var image = File.Create(program))
        {
            var emitted = run.Output
                .WithOptions(run.Output.Options.WithOutputKind(OutputKind.ConsoleApplication)).Emit(image);
            Assert.True(emitted.Success, string.Join(Environment.NewLine, emitted.Diagnostics));
        }

        File.WriteAllText(Path.Join(folder, "HarnessProgram.runtimeconfig.json"), Knobs);
        var (exit, output, text) = ChildProcess.Run(
            ChildProcess.Dotnet(folder, [program]), TimeSpan.FromMinutes(2));
        Assert.True(exit == 0, text);
        return output;
    }
}

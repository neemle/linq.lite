using System.Runtime.InteropServices;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoImageCommandTests
{
    private const string Info = "sdk=10.0.405 rid=linux-musl-x64 generated=1 bytes=4 PT_INTERP=0 DT_NEEDED=0 "
        + "IL2xxx_IL3xxx_warnings=0\n";

    [Fact]
    public void TheImageContextLeavesOutTheBuildOutputOfEveryFolderItTakes()
    {
        var lines = File.ReadAllLines(Path.Join(RepoRoot.Find(), ".dockerignore"));

        var taken = Array.FindLastIndex(lines, line => line.StartsWith('!'));

        Assert.Contains("!tools/Neemle.LinqLite.Tools", lines);
        Assert.True(Array.LastIndexOf(lines, "**/bin") > taken);
        Assert.True(Array.LastIndexOf(lines, "**/obj") > taken);
    }

    [Fact]
    public void TheRestoreIsAStaticNativeRestoreForTheImageArchitecture()
    {
        var folder = Directory.CreateTempSubdirectory("demo-image").FullName;
        var calls = new List<ProcessCall>();
        var command = Command(
            call =>
            {
                calls.Add(call);
                return new ProcessResult(7, "", "");
            },
            TextWriter.Null,
            ("LINQLITE_VERSION", "1.2.3"), ("OPTIMIZATION", "Size"), ("MSBUILD_EXTRA", " -p:A=1  -p:B=2 "));

        var code = command.Execute(["restore"], folder, folder, Architecture.Arm64);

        var call = Assert.Single(calls);
        Assert.Equal((7, "dotnet", true), (code, call.File, call.Inherited));
        Assert.Equal(folder, call.Folder);
        string[] expected =
        [
            "restore", "samples/Demo", "-r", "linux-musl-arm64", "--nologo", "-p:Configuration=Release",
            "-p:LinqLitePackageVersion=1.2.3", "-p:LinqLiteEnabled=true", "-p:PublishAot=true",
            "-p:StaticExecutable=true", "-p:InvariantGlobalization=true", "-p:OptimizationPreference=Size",
            "-p:EmitCompilerGeneratedFiles=true",
            "-p:CompilerGeneratedFilesOutputPath=" + Path.Join(folder, "gen"), "-p:A=1", "-p:B=2",
        ];
        Assert.Equal(expected, call.Arguments);
    }

    [Fact]
    public void APublishThatKeepsTheRulesWritesTheInfoLineAndTheLog()
    {
        var folder = Published(1);
        using var output = new StringWriter();
        var command = Command(call => Answer(call, "built\n", "", ""), output);

        var code = command.Execute(["publish"], folder, folder, Architecture.X64);

        Assert.Equal((0, Info), (code, output.ToString()));
        Assert.Equal(Info, File.ReadAllText(Path.Join(folder, "info.txt")));
        Assert.Equal("built\n", File.ReadAllText(Path.Join(folder, "publish.log")));
    }

    [Theory]
    [InlineData("warning CS8032: x", "", "", "true", 1, "generator did not load")]
    [InlineData("error AD0001: x", "", "", "true", 1, "generator did not load")]
    [InlineData("", "  INTERP  0x1", "", "true", 1, "binary has a PT_INTERP header")]
    [InlineData("", "", " 0x1 (NEEDED) libc", "true", 1, "binary has DT_NEEDED entries")]
    [InlineData("a: warning IL2026: b", "", "", "true", 1, "publish log has 1 lines with IL2xxx or IL3xxx")]
    [InlineData("a: warning IL3050: b", "", "", "true", 1, "publish log has 1 lines with IL2xxx or IL3xxx")]
    [InlineData("", "", "", "true", 0, "0 generated sources with LINQLITE_ENABLED=true")]
    [InlineData("", "", "", "false", 1, "1 generated sources with LINQLITE_ENABLED=false")]
    public void APublishThatBreaksARuleFails(
        string log, string headers, string section, string enabled, int sources, string problem)
    {
        var folder = Published(sources);
        var command = Command(
            call => Answer(call, log, headers, section), TextWriter.Null, ("LINQLITE_ENABLED", enabled));

        var failure = Assert.Throws<ToolFailure>(
            () => command.Execute(["publish"], folder, folder, Architecture.X64));

        Assert.Equal(problem, failure.Message);
    }

    [Theory]
    [InlineData("dotnet", "publish failed with exit code 3")]
    [InlineData("readelf", "readelf failed with exit code 3")]
    public void AFailedProcessFailsThePublish(string file, string problem)
    {
        var folder = Published(1);
        var command = Command(
            call => call.File == file ? new ProcessResult(3, "", "") : Answer(call, "", "", ""), TextWriter.Null);

        var failure = Assert.Throws<ToolFailure>(
            () => command.Execute(["publish"], folder, folder, Architecture.X64));

        Assert.Equal(problem, failure.Message);
    }

    [Theory]
    [InlineData()]
    [InlineData("pack")]
    public void AnUnknownStepIsAUsageError(params string[] args)
    {
        var command = Command(_ => new ProcessResult(0, "", ""), TextWriter.Null);

        Assert.Throws<ToolUsage>(() => command.Execute(args, "", "", Architecture.X64));
    }

    [Fact]
    public void AnArchitectureWithoutAMuslRuntimeFails()
    {
        var command = Command(_ => new ProcessResult(0, "", ""), TextWriter.Null);

        var failure = Assert.Throws<ToolFailure>(() => command.Execute(["restore"], "", "", Architecture.X86));

        Assert.Equal("unsupported X86", failure.Message);
    }

    private static DemoImageCommand Command(
        Func<ProcessCall, ProcessResult> run, TextWriter output, params (string Name, string Value)[] variables)
    {
        var context = new ToolContext(output, name => Array.Find(variables, v => v.Name == name).Value);
        return new DemoImageCommand(run, context, TextWriter.Null);
    }

    private static ProcessResult Answer(ProcessCall call, string log, string headers, string section)
    {
        if (call.File == "readelf")
        {
            return new ProcessResult(0, call.Arguments[0] == "-lW" ? headers : section, "");
        }

        return new ProcessResult(0, call.Arguments[0] == "--version" ? "10.0.405\n" : log, "");
    }

    private static string Published(int sources)
    {
        var folder = Directory.CreateTempSubdirectory("demo-image").FullName;
        DemoReportFixture.Write(folder, "bin/Demo", "abcd");
        for (var at = 0; at < sources; at++)
        {
            DemoReportFixture.Write(folder, $"gen/g/{at}.cs", "");
        }

        return folder;
    }
}

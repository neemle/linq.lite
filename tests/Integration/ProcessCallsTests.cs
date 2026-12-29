using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ProcessCallsTests
{
    [Fact]
    public void TheOutputIsCapturedOrWrittenToItsFileAndTheExitCodeIsKept()
    {
        var file = Path.Join(Directory.CreateTempSubdirectory("calls").FullName, "out.txt");

        var captured = ProcessCalls.Run(new ProcessCall("sh", ["-c", "echo out; echo err >&2; exit 3"]));
        var written = ProcessCalls.Run(new ProcessCall("sh", ["-c", "echo out"]) { OutputFile = file });
        var inherited = ProcessCalls.Run(new ProcessCall("sh", ["-c", "exit 4"]) { Inherited = true });

        Assert.Equal(new ProcessResult(3, "out\n", "err\n"), captured);
        Assert.Equal(new ProcessResult(0, "", ""), written);
        Assert.Equal("out\n", File.ReadAllText(file));
        Assert.Equal(4, inherited.ExitCode);
    }

    [Fact]
    public void AClearedEnvironmentHoldsOnlyTheGivenVariablesAndTheFolderIsTheWorkingDirectory()
    {
        var folder = Directory.CreateTempSubdirectory("calls").FullName;
        File.WriteAllText(Path.Join(folder, "a"), "content");

        var cleared = ProcessCalls.Run(new ProcessCall("/usr/bin/env", [])
        {
            ClearVariables = true,
            Variables = new Dictionary<string, string> { ["DOTNET_gcConcurrent"] = "0" },
        });
        var read = ProcessCalls.Run(new ProcessCall("/bin/cat", ["a"]) { Folder = folder });

        Assert.Equal("DOTNET_gcConcurrent=0\n", cleared.Output);
        Assert.Equal("content", read.Output);
    }

    [Fact]
    public void AProgramThatCannotBeStartedFails()
    {
        var failure = Assert.Throws<ToolFailure>(() => ProcessCalls.Run(new ProcessCall("no-such-program-277", [])));

        Assert.StartsWith("could not start no-such-program-277", failure.Message, StringComparison.Ordinal);
    }
}

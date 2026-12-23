using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The fixtures are captures of real --measure runs, cut to the mode line and to some scenario lines without their bytes
// column: ModeOff as the JIT demo printed it on a local machine and as the NativeAOT demo printed it in the CI measure
// job (the "aot: " prefix of the job log removed), ModeConcurrent from a JIT run with DOTNET_gcConcurrent=1. The
// missing and the doubled cases are built here from those lines. The found lines below are written out as the log
// shows them, with the punctuation escaped.
public sealed class GcModeCheckTests : IDisposable
{
    private const string ModeOff = "gcmode concurrent=False server=False";
    private const string ModeConcurrent = "gcmode concurrent=True server=False";
    private const string FoundOff = @"gcmode concurrent\=False server\=False";
    private const string FoundConcurrent = @"gcmode concurrent\=True server\=False";

    private const string Scenarios =
        "where-select-count zero\nwhere-select-tolist nomore\nvarying-capture-where-select-sum info\n";

    private static readonly string[] Files = ["jit-off.err", "jit-on.err", "aot-off.err", "aot-on.err"];

    private readonly string _dir = Directory.CreateTempSubdirectory("gcmode-").FullName;

    public GcModeCheckTests()
    {
        foreach (var file in Files)
        {
            Write(file, ModeOff);
        }
    }

    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void FourRunsThatEachPrintTheIntendedLineOncePass()
    {
        var (code, error) = Check(_dir);

        Assert.Equal(0, code);
        Assert.Empty(error);
    }

    [Theory]
    [InlineData("jit-off.err", "JIT, generator off")]
    [InlineData("jit-on.err", "JIT, generator on")]
    [InlineData("aot-off.err", "NativeAOT, generator off")]
    [InlineData("aot-on.err", "NativeAOT, generator on")]
    public void ARunWithoutTheModeLineIsTheOnlyOneNamedWithNothingFound(string file, string run)
    {
        Write(file);

        var (code, error) = Check(_dir);

        Assert.Equal(1, code);
        Assert.Equal([Problem(run, "nothing")], error);
    }

    [Theory]
    [InlineData("jit-off.err", "JIT, generator off")]
    [InlineData("aot-on.err", "NativeAOT, generator on")]
    public void AnAbsentFileFailsAndItsRunIsNamed(string file, string run)
    {
        File.Delete(Path.Join(_dir, file));

        var (code, error) = Check(_dir);

        Assert.Equal(1, code);
        Assert.Equal([Problem(run, "nothing")], error);
    }

    [Fact]
    public void ALineDoubledInOneRunWhileAnotherHasNoneFailsAndNamesBoth()
    {
        Write("jit-off.err", ModeOff, ModeOff);
        Write("jit-on.err");

        var (code, error) = Check(_dir);

        Assert.Equal(1, code);
        Assert.Equal(
            [Problem("JIT, generator off", $"{FoundOff} | {FoundOff}"), Problem("JIT, generator on", "nothing")],
            error);
    }

    [Fact]
    public void AWrongValueInOneRunIsPrintedWithTheNameOfThatRun()
    {
        Write("aot-off.err", ModeConcurrent);

        var (code, error) = Check(_dir);

        Assert.Equal(1, code);
        Assert.Equal([Problem("NativeAOT, generator off", FoundConcurrent)], error);
    }

    [Fact]
    public void EveryWrongRunIsReportedInOneExecution()
    {
        Write("jit-off.err", ModeConcurrent);
        Write("jit-on.err");
        Write("aot-off.err", ModeOff, ModeConcurrent);
        File.Delete(Path.Join(_dir, "aot-on.err"));

        var (code, error) = Check(_dir);

        Assert.Equal(1, code);
        Assert.Equal(
            [
                Problem("JIT, generator off", FoundConcurrent),
                Problem("JIT, generator on", "nothing"),
                Problem("NativeAOT, generator off", $"{FoundOff} | {FoundConcurrent}"),
                Problem("NativeAOT, generator on", "nothing"),
            ],
            error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("absent")]
    public void AnEmptyOrAbsentDirectoryNeverPasses(string below)
    {
        var empty = Directory.CreateDirectory(Path.Join(_dir, "empty")).FullName;

        var (code, error) = Check(Path.Join(empty, below));

        Assert.Equal(1, code);
        Assert.Equal(
            [
                Problem("JIT, generator off", "nothing"),
                Problem("JIT, generator on", "nothing"),
                Problem("NativeAOT, generator off", "nothing"),
                Problem("NativeAOT, generator on", "nothing"),
            ],
            error);
    }

    [Fact]
    public void AFoundLineCannotActAsAWorkflowCommandInTheLog()
    {
        Write("jit-on.err", "gcmode ::error::x ##[group]y\u001b[31m");

        var (code, error) = Check(_dir);

        Assert.Equal(1, code);
        var line = Assert.Single(error);
        Assert.DoesNotContain("::", line, StringComparison.Ordinal);
        Assert.DoesNotContain("##[", line, StringComparison.Ordinal);
        Assert.DoesNotContain('\u001b', line);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void AnArgumentListOfTheWrongSizeIsRefusedWithTheUsage(int count)
    {
        var (code, error) = Check([.. Enumerable.Repeat(_dir, count)]);

        Assert.Equal(1, code);
        Assert.Equal(["usage: gcmode-check <dir>"], error);
    }

    private static string Problem(string run, string found) =>
        $"{run}: expected {ModeOff} exactly once, found: {found}";

    private static (int Code, string[] Error) Check(params string[] args)
    {
        using var error = new StringWriter();
        var code = Commands.Run(["gcmode-check", .. args], error);
        return (code, error.ToString().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
    }

    private void Write(string file, params string[] modes) =>
        File.WriteAllText(Path.Join(_dir, file), string.Concat(modes.Select(m => m + "\n")) + Scenarios);
}

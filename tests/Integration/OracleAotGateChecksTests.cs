using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGateChecksTests : IDisposable
{
    private readonly OracleArtifactFixture artifacts = new();

    [Fact]
    public void AFileThatIsListedAndMissingIsNamed()
    {
        artifacts.Delete(OracleArtifactFixture.AotOn, "output.txt");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-aot/on: output.txt is missing");
    }

    [Theory]
    [InlineData("chain3\tresult9")]
    [InlineData("a longer replacement line that changes the size of the file as well")]
    public void AFileAlteredAfterPackingIsNamed(string replacement)
    {
        artifacts.Alter(OracleArtifactFixture.AotOff, "output.txt", Output(3, replacement));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-aot/off: output.txt was altered after it was packed");
    }

    [Fact]
    public void AManifestThatStatesOtherBytesThanTheFileHoldsIsNamed()
    {
        artifacts.Edit(
            OracleArtifactFixture.JitOn,
            m => m with { Files = m.Files.Select(WithMoreBytes).ToList() });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-jit/on: gen.txt was altered after it was packed");
    }

    [Fact]
    public void AnOutputThatIsEmptyIsNamed()
    {
        artifacts.Write(OracleArtifactFixture.JitOn, "output.txt", "");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-jit/on: output.txt is empty");
    }

    [Theory]
    [InlineData(OracleArtifactFixture.JitOn, "report.sarif")]
    [InlineData(OracleArtifactFixture.JitOn, "alloc-gate.json")]
    [InlineData(OracleArtifactFixture.AotOff, "aot.log")]
    [InlineData(OracleArtifactFixture.AotOn, "gen.txt")]
    [InlineData(OracleArtifactFixture.AotOn, "output.txt")]
    [InlineData(OracleArtifactFixture.JitOn, "output-off.txt")]
    public void ARequiredFileThatTheManifestDoesNotListIsNamed(string slot, string name)
    {
        artifacts.Edit(slot, m => m with { Files = m.Files.Where(f => f.Path != name).ToList() });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, $"{slot}: {name} is not listed in the manifest");
    }

    [Fact]
    public void AFileNameThatLeavesTheArtifactFolderIsRefused()
    {
        artifacts.Edit(
            OracleArtifactFixture.AotOn,
            m => m with { Files = [.. m.Files, new ArtifactFile("../outside.txt", 1, "00")] });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "../outside.txt is not a plain file name");
    }

    [Fact]
    public void AnotherProgramThanTheOracleIsNamed()
    {
        artifacts.Edit(
            OracleArtifactFixture.AotOff,
            m => OracleArtifactFixture.WithFact(m, "program_sha256", "other"));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the artifacts were not built from one oracle program");
        GateAssert.Names(failure, "oracle-aot/off: other");
    }

    [Fact]
    public void AProgramDigestThatWasNotRecordedIsNamed()
    {
        artifacts.Edit(
            OracleArtifactFixture.JitOn,
            m => OracleArtifactFixture.WithFact(m, "program_sha256", null));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-jit/on: not recorded");
    }

    [Fact]
    public void ACountLineThatDiffersFromTheOneOfTheOracleArtifactIsNamedWithBothLines()
    {
        var other = $"3 5 2 1 {OracleArtifactFixture.Lines.Count + 1}";
        artifacts.Write(OracleArtifactFixture.AotOn, "gen.txt", $"coverage\n{other}\n");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the count lines of the generator differ");
        GateAssert.Names(failure, $"oracle-aot/on: {other}");
        GateAssert.Names(failure, $"oracle-jit/on: {OracleArtifactFixture.CountsLine}");
    }

    [Fact]
    public void AGenOutputWithoutTheLineOfCountsIsRefused()
    {
        artifacts.Write(OracleArtifactFixture.JitOn, "gen.txt", "coverage: 1 emitter branches, 0 uncovered\n");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "does not end with the line of five counts");
    }

    [Fact]
    public void OutputsWithMoreRecordsThanTheGeneratorPrintedAreNamedForEveryArtifact()
    {
        var extra = string.Join('\n', [.. OracleArtifactFixture.Lines, "chain9\tresult9"]) + "\n";
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            artifacts.Write(slot, "output.txt", extra);
        }

        var (_, failure) = artifacts.Attempt();

        var printed = OracleArtifactFixture.Lines.Count;
        var wrong = $"the output holds {printed + 1} records, the generator printed {printed}";
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            GateAssert.Names(failure, $"{slot}: {wrong}");
        }
    }

    [Fact]
    public void AFinalRecordWithoutANewlineCountsAsARecordOfTheGeneratorCount()
    {
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            artifacts.Write(slot, "output.txt", string.Join('\n', OracleArtifactFixture.Records(slot)));
        }

        var (_, failure) = artifacts.Attempt();

        Assert.Null(failure);
    }

    [Fact]
    public void OneOutputWithFewerRecordsThanTheGeneratorPrintedIsNamed()
    {
        var shorter = string.Join('\n', OracleArtifactFixture.Lines.Take(OracleArtifactFixture.Lines.Count - 1)) + "\n";
        artifacts.Write(OracleArtifactFixture.AotOff, "output.txt", shorter);

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, $"oracle-aot/off: the output holds {OracleArtifactFixture.Lines.Count - 1} records");
        GateAssert.NamesNot(failure, "oracle-aot/on: the output holds");
    }

    [Fact]
    public void ALineChangedInTheNativeAotOnOutputNamesTheRecordAndPrintsBothLines()
    {
        artifacts.Write(OracleArtifactFixture.AotOn, "output.txt", Output(3, "chain3\tchanged"));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "NativeAOT on differs from JIT on: first differing record chain3");
        GateAssert.Names(failure, "jit on: chain3\\tresult3");
        GateAssert.Names(failure, "aot on: chain3\\tchanged");
        GateAssert.Names(failure, "NativeAOT on differs from NativeAOT off: first differing record chain3");
    }

    [Fact]
    public void ALineChangedInTheNativeAotOffOutputIsNamedAsTheOffDifferenceOnly()
    {
        artifacts.Write(OracleArtifactFixture.AotOff, "output.txt", Output(2, "chain2\tchanged"));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "NativeAOT on differs from NativeAOT off: first differing record chain2");
        GateAssert.Names(failure, "aot off: chain2\\tchanged");
        GateAssert.NamesNot(failure, "differs from JIT on");
    }

    [Fact]
    public void ALineChangedInTheOracleOutputIsNamedAsTheJitDifferenceOnly()
    {
        artifacts.Write(OracleArtifactFixture.JitOn, "output.txt", Output(0, "chain0\tchanged"));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "NativeAOT on differs from JIT on: first differing record chain0");
        GateAssert.NamesNot(failure, "differs from NativeAOT off");
    }

    [Theory]
    [InlineData("3")]
    [InlineData("12")]
    public void ABuildThatReportsIlWarningsIsNamedWithTheirNumber(string warnings)
    {
        artifacts.Edit(
            OracleArtifactFixture.AotOn,
            m => OracleArtifactFixture.WithFact(m, "il_warnings", warnings));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, $"oracle-aot/on: IL2xxx or IL3xxx warnings of the build: {warnings}, expected 0");
    }

    [Fact]
    public void ABuildThatDidNotRecordItsIlWarningsIsNamed()
    {
        artifacts.Edit(
            OracleArtifactFixture.AotOff,
            m => OracleArtifactFixture.WithFact(m, "il_warnings", null));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-aot/off: IL2xxx or IL3xxx warnings of the build: not recorded");
    }

    [Fact]
    public void AFailedGatePrintsNoSuccessSummary()
    {
        artifacts.Write(OracleArtifactFixture.AotOn, "output.txt", Output(1, "chain1\tchanged"));

        var (published, _) = artifacts.Attempt();

        GateAssert.NamesNot(published, "identical to JIT on");
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }

    private static ArtifactFile WithMoreBytes(ArtifactFile file)
    {
        return file.Path == "gen.txt" ? file with { Bytes = file.Bytes + 1 } : file;
    }

    private static string Output(int index, string replacement)
    {
        var lines = OracleArtifactFixture.Lines.Select((l, i) => i == index ? replacement : l);
        return string.Join('\n', lines) + "\n";
    }
}

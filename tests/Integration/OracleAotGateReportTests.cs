using System.Security.Cryptography;
using System.Text;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGateReportTests : IDisposable
{
    private readonly OracleArtifactFixture artifacts = new();

    [Fact]
    public void ArtifactsThatAgreeLetTheGatePassAndPrintTheRecordCountsOfEveryOutput()
    {
        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, $"the generator printed {OracleArtifactFixture.Lines.Count} records");
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            var line = $"{slot}: {OracleArtifactFixture.Lines.Count} records, generator counts ";
            GateAssert.Names(published, line + OracleArtifactFixture.CountsLine);
        }

        GateAssert.Names(published, "NativeAOT on identical to JIT on and to NativeAOT off");
    }

    [Fact]
    public void TheGatePrintsTheBytesOfEveryFileOfEveryArtifact()
    {
        var output = Encoding.UTF8.GetByteCount(string.Join('\n', OracleArtifactFixture.Lines) + "\n");

        var (published, _) = artifacts.Attempt();

        GateAssert.Names(published, $"output.txt {output} bytes");
        GateAssert.Names(published, $"gen.zip {"zip of the tree".Length} bytes");
    }

    [Fact]
    public void TheGatePrintsTheSha256OfEveryOutputAndTheProgramDigestOfEveryArtifact()
    {
        var text = string.Join('\n', OracleArtifactFixture.Lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        var program = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("program")));

        var (published, _) = artifacts.Attempt();

        foreach (var slot in OracleArtifactFixture.Slots)
        {
            GateAssert.Names(published, $"{slot}: {OracleArtifactFixture.Lines.Count} records");
        }

        GateAssert.Names(published, $"output.txt {text.Length} bytes sha256 {digest}");
        GateAssert.Names(published, $"program_sha256 {program}");
    }

    [Fact]
    public void IdenticalTreesAreReportedAsByteIdenticalWithTheNumberOfFilesCompared()
    {
        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, $"byte-identical, {OracleArtifactFixture.Tree.Count} files compared, 0 differ");
    }

    [Fact]
    public void ADifferingGeneratedFileIsNamedAndTheGateStillPasses()
    {
        artifacts.SetTree(OracleArtifactFixture.AotOn, OracleArtifactFixture.TreeWith("a.cs", "class Other;"));

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, "not identical");
        GateAssert.Names(published, "1 differ");
        GateAssert.Names(published, "  differs: a.cs");
        GateAssert.NamesNot(published, "differs: dir/b.cs");
    }

    [Fact]
    public void AFileOnlyInTheNativeAotOnTreeIsNamedAndTheGateStillPasses()
    {
        artifacts.SetTree(OracleArtifactFixture.AotOn, OracleArtifactFixture.TreeWith("c.cs", "class C;"));

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, $"{OracleArtifactFixture.Tree.Count} files compared");
        GateAssert.Names(published, "  only in NativeAOT on: c.cs");
    }

    [Fact]
    public void AFileOnlyInTheJitOnTreeIsNamedAndTheGateStillPasses()
    {
        artifacts.SetTree(OracleArtifactFixture.JitOn, OracleArtifactFixture.TreeWith("dir/d.cs", "class D;"));

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, "  only in JIT on: dir/d.cs");
    }

    [Theory]
    [InlineData(OracleArtifactFixture.JitOn)]
    [InlineData(OracleArtifactFixture.AotOn)]
    public void AnArtifactWithoutTheIndexOfTheTreeIsReportedAndTheGateStillPasses(string slot)
    {
        string[] tree = ["gen-index.json", "gen.zip"];
        artifacts.Edit(slot, m => m with { Files = m.Files.Where(f => !tree.Contains(f.Path)).ToList() });

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, "not compared");
        GateAssert.Names(published, "no index of the generated tree in the artifact");
    }

    [Fact]
    public void AnIndexThatIsNotReadableIsReportedAndTheGateStillPasses()
    {
        artifacts.Write(OracleArtifactFixture.AotOn, "gen-index.json", "not json");

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, "not compared");
        GateAssert.Names(published, "the index is not readable");
    }

    [Fact]
    public void AnIndexThatListsAPathTwiceIsReportedAndTheGateStillPasses()
    {
        var twice = """[{"Path":"a.cs","Bytes":1,"Sha256":"00"},{"Path":"a.cs","Bytes":1,"Sha256":"00"}]""";
        artifacts.Write(OracleArtifactFixture.JitOn, "gen-index.json", twice);

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, "the index lists a path twice");
    }

    [Fact]
    public void TheTreeReportIsPrintedAlsoWhenAnOutputCheckFails()
    {
        artifacts.SetTree(OracleArtifactFixture.AotOn, OracleArtifactFixture.TreeWith("a.cs", "class Other;"));
        artifacts.Write(OracleArtifactFixture.AotOn, "output.txt", OracleArtifactFixture.OutputWithoutFirstLine());

        var (published, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the output holds");
        GateAssert.Names(published, "  differs: a.cs");
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }
}

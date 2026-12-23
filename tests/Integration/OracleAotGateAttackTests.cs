using System;
using System.IO;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGateAttackTests : IDisposable
{
    private readonly OracleArtifactFixture artifacts = new();

    [Fact]
    public void AnUnterminatedExtraRecordMustFailTheCountCheck()
    {
        var output = string.Join('\n', OracleArtifactFixture.Lines)
            + "\nextra\tunterminated";

        foreach (var slot in OracleArtifactFixture.Slots)
        {
            artifacts.Write(slot, "output.txt", output);
        }

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the output holds");
    }

    [Fact]
    public void ATreeIndexPathCannotInjectAWorkflowCommand()
    {
        const string command = "::add-mask::attacker-controlled-value";
        artifacts.SetTree(
            OracleArtifactFixture.AotOn,
            OracleArtifactFixture.TreeWith("generated.cs\n" + command, "class C;"));

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        Assert.DoesNotContain("\n" + command, published, StringComparison.Ordinal);
    }

    [Fact]
    public void ByteDifferentOutputsWithEqualDecodedTextMustNameTheDifference()
    {
        var slot = OracleArtifactFixture.AotOn;
        var output = string.Join('\n', OracleArtifactFixture.Lines) + "\n";

        // ReadAllText strips the UTF-8 BOM, while the output bytes still differ.
        artifacts.Write(slot, "output.txt", "\ufeff" + output);
        var description = ArtifactDigest.Describe(artifacts.FolderOf(slot), "output.txt");
        artifacts.Edit(
            slot,
            m => m with
            {
                Files = m.Files.Select(f => f.Path == "output.txt" ? description : f).ToList(),
            });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "NativeAOT on differs from JIT on");
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }
}

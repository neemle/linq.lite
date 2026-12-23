using System;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGateMarkdownAttackTests
{
    [Fact]
    public void TreeIndexPathCannotInjectMarkdownIntoTheSummary()
    {
        using var artifacts = new OracleArtifactFixture();
        artifacts.SetTree(
            OracleArtifactFixture.AotOn,
            OracleArtifactFixture.TreeWith("**injected**.cs", "class C;"));

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        Assert.DoesNotContain("**injected**", published, StringComparison.Ordinal);
    }
}

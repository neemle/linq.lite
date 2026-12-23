using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGateLogSafetyTests : IDisposable
{
    private const string Command = "::add-mask::attacker-value";

    private readonly OracleArtifactFixture artifacts = new();

    [Fact]
    public void AFileNameInTheManifestCannotInjectACommandIntoTheSummary()
    {
        artifacts.Write(OracleArtifactFixture.AotOn, "extra\n" + Command, "content");

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        Assert.DoesNotContain("\n::", published, StringComparison.Ordinal);
        GateAssert.Names(published, "extra\\n:\\:add-mask");
    }

    [Fact]
    public void AMissingFileNameCannotInjectACommandIntoTheFailureMessage()
    {
        artifacts.Write(OracleArtifactFixture.JitOn, "extra\n" + Command, "content");
        artifacts.Delete(OracleArtifactFixture.JitOn, "extra\n" + Command);

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "is missing");
        Assert.DoesNotContain("\n::", failure!, StringComparison.Ordinal);
    }

    [Fact]
    public void AChannelInTheManifestCannotInjectACommandIntoTheFailureMessage()
    {
        var channel = "11.0.x\n" + Command;
        artifacts.Edit(OracleArtifactFixture.AotOn, m => m with { Identity = m.Identity with { Channel = channel } });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "is for channel");
        Assert.DoesNotContain("\n::", failure!, StringComparison.Ordinal);
    }

    [Fact]
    public void AProgramDigestFactCannotInjectACommandIntoTheFailureMessage()
    {
        artifacts.Edit(
            OracleArtifactFixture.AotOff,
            m => OracleArtifactFixture.WithFact(m, "program_sha256", "p\n" + Command));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the artifacts were not built from one oracle program");
        Assert.DoesNotContain("\n::", failure!, StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordLineThatLooksLikeACommandIsPrintedEscaped()
    {
        var lines = OracleArtifactFixture.Lines.Select((l, i) => i == 2 ? "::warning::x\tresult" : l);
        artifacts.Write(OracleArtifactFixture.AotOn, "output.txt", string.Join('\n', lines) + "\n");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "first differing record");
        Assert.DoesNotContain("::warning::", failure!, StringComparison.Ordinal);
    }

    [Fact]
    public void AFolderNameCannotInjectACommandIntoTheManifestFailure()
    {
        var name = "bad\n" + Command;
        artifacts.Rename(OracleArtifactFixture.AotOn, name);
        File.WriteAllText(Path.Join(artifacts.Root, name, "manifest.json"), "{}");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "is not readable");
        Assert.DoesNotContain("\n::", failure!, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkdownInAnExternalNameIsEscapedInTheSummary()
    {
        var tree = OracleArtifactFixture.TreeWith("a|b`c<img src=x>[l](u).cs", "class C;");
        artifacts.SetTree(OracleArtifactFixture.AotOn, tree);

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, "a\\|b\\`c\\<img src=x\\>\\[l\\](u).cs");
    }

    [Theory]
    [InlineData("a\nb", "a\\nb")]
    [InlineData("a\rb", "a\\rb")]
    [InlineData("a\tb", "a\\tb")]
    [InlineData("a\u0001b", "a\\u0001b")]
    [InlineData("a\u2028b", "a\\u2028b")]
    [InlineData("a\u202eb", "a\\u202eb")]
    [InlineData("::x", ":\\:x")]
    [InlineData(":::x", ":\\:\\:x")]
    [InlineData("##[error]x", "##\\[error\\]x")]
    [InlineData("a|`<>[]\\b", "a\\|\\`\\<\\>\\[\\]\\\\b")]
    [InlineData("plain text 1.0.x", "plain text 1.0.x")]
    public void LogTextEscapesWhatCouldForgeALineOrAMarkdownElement(string text, string expected)
    {
        Assert.True(text.Safe() == expected, "the escaped text");
    }

    [Fact]
    public void LogTextOfNothingIsEmpty()
    {
        string? none = null;

        Assert.Equal("", none.Safe());
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }
}

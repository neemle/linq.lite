using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PinsFailureInputTests
{
    private const string Floating = "10.0-alpine-aot";
    private const string Pinned = "10.0.405-alpine3.24-aot";

    [Theory]
    [InlineData("check")]
    [InlineData("refresh")]
    public void ARegistryThatAnswers404IsAFailureAndTheFileStaysAsItWas(string subcommand)
    {
        using var workspace = Pinned405(FakeRegistry.DigestOf(Pinned));
        var before = workspace.Dockerfile;

        var withoutImages = new FakeRegistry();
        withoutImages.Offer("10.0", "maintenance");

        var (code, output) = workspace.Run(subcommand, withoutImages);

        Assert.Equal(2, code);
        Assert.Contains("404", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Theory]
    [InlineData("check")]
    [InlineData("refresh")]
    public void AMissingDockerfileIsAFailure(string subcommand)
    {
        using var workspace = Pinned405(FakeRegistry.DigestOf(Pinned));
        workspace.DeleteDockerfile();

        var (code, output) = workspace.Run(subcommand, Registry());

        Assert.Equal(2, code);
        Assert.Contains($"pins {subcommand}:", output);
    }

    [Theory]
    [InlineData("check")]
    [InlineData("refresh")]
    public void AnAnswerWithoutTheDigestHeaderIsAFailureAndTheFileStaysAsItWas(string subcommand)
    {
        var registry = Registry();
        registry.Answer(Floating);
        using var workspace = Pinned405(FakeRegistry.DigestOf(Pinned));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run(subcommand, registry);

        Assert.Equal(2, code);
        Assert.Contains("Docker-Content-Digest", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Theory]
    [InlineData("check")]
    [InlineData("refresh")]
    public void ADigestHeaderWithTwoValuesIsAFailureAndTheFileStaysAsItWas(string subcommand)
    {
        var registry = Registry();
        registry.Answer(Floating, FakeRegistry.DigestOf(Pinned), FakeRegistry.DigestOf("another"));
        using var workspace = Pinned405(FakeRegistry.DigestOf(Pinned));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run(subcommand, registry);

        Assert.Equal(2, code);
        Assert.Contains("exactly one Docker-Content-Digest", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Fact]
    public void WhenNoTagOfTheLineHasTheDigestOfTheFloatingTagRefreshFailsAndEditsNothing()
    {
        var registry = Registry();
        registry.Answer(Floating, FakeRegistry.DigestOf("a digest that no tag has"));
        using var workspace = Pinned405(FakeRegistry.DigestOf(Pinned));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run("refresh", registry);

        Assert.Equal(2, code);
        Assert.Contains("no exact tag", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Fact]
    public void AfterARollbackOfTheFloatingTagRefreshFindsTheExactTagAmongManyNewerOnes()
    {
        var registry = Registry();
        var newer = Enumerable.Range(406, 20).Select(patch => $"10.0.{patch}-alpine3.24-aot").ToArray();
        registry.Publish(newer);
        registry.Point(Floating, Pinned);
        using var workspace = Pinned405(null);

        var (code, _) = workspace.Run("refresh", registry);

        Assert.Equal(0, code);
        Assert.Contains(PinsWorkspace.Stage("10.0", Pinned, FakeRegistry.DigestOf(Pinned)), workspace.Dockerfile);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("7")]
    [InlineData("{}")]
    [InlineData("{\"tags\":null}")]
    [InlineData("{\"tags\":\"x\"}")]
    [InlineData("{\"tags\":{}}")]
    [InlineData("{\"tags\":[1]}")]
    [InlineData("{\"tags\":[null]}")]
    [InlineData("{\"tags\":[\"\\uD800\"]}")]
    [InlineData("not json")]
    public void ATagListOfAnUnexpectedShapeExitsTwoAndTheFileStaysAsItWas(string body)
    {
        var registry = Registry();
        registry.TagListBody = body;
        using var workspace = Pinned405(FakeRegistry.DigestOf(Pinned));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run("refresh", registry);

        Assert.Equal(2, code);
        Assert.Contains("pins refresh:", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Theory]
    [InlineData("check")]
    [InlineData("refresh")]
    public void AStageWhoseTagBelongsToAnotherChannelIsAFailureAndTheFileStaysAsItWas(string subcommand)
    {
        var registry = Registry();
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", "11.0.101-alpine3.24-aot"));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run(subcommand, registry);

        Assert.Equal(2, code);
        Assert.Contains("another channel", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    private static PinsWorkspace Pinned405(string? digest)
    {
        return new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Pinned, digest));
    }

    private static FakeRegistry Registry()
    {
        var registry = new FakeRegistry();
        registry.Publish(Pinned, "10.0.404-alpine3.24-aot");
        registry.Point(Floating, Pinned);
        registry.Offer("10.0", "maintenance");
        return registry;
    }
}

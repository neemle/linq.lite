// Provenance: item LINQ-296, rule 803 pass FULL, round 2 (finding F4). Written by DEV from the description of the
// proposal, because the reviewer's source text was not on the item.
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PinsOversizedTagTests
{
    private const string Pinned = "10.0.405-alpine3.24-aot";
    private const string Oversized = "10.0.99999999999999999999-alpine3.24-aot";

    [Fact]
    public void RefreshExitsWith2AndKeepsTheDockerfileWhenARegistryTagHasAPatchTooLargeForAnInt()
    {
        var registry = new FakeRegistry();
        registry.Publish(Pinned, Oversized);
        registry.Point("10.0-alpine-aot", Pinned);
        using var workspace = new PinsWorkspace(
            "10.0.100",
            PinsWorkspace.Stage("10.0", Pinned, FakeRegistry.DigestOf(Pinned)));
        var before = workspace.Dockerfile;
        using var http = new HttpClient(registry);
        using var output = new StringWriter();

        var code = PinsCommand.Execute(["refresh"], workspace.Root, http, output);

        Assert.Equal(2, code);
        Assert.Equal(before, workspace.Dockerfile);
    }
}

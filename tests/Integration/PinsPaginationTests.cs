// Provenance: item LINQ-296, rule 803 pass FULL, round 2 (finding F5). Written by DEV from the description of the
// proposal, because the reviewer's source text was not on the item.
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PinsPaginationTests
{
    private const string Pinned = "10.0.405-alpine3.24-aot";
    private const string Older = "10.0.404-alpine3.24-aot";
    private const string Exact = "10.0.406-alpine3.24-aot";

    [Fact]
    public void RefreshFindsTheExactTagOnALaterPageOfTheTagListThatARelativeLinkNames()
    {
        var registry = new PagedRegistry(
            uri => uri.Query.Contains("last=", StringComparison.Ordinal)
                ? ([Exact], null)
                : ([Pinned, Older], "/v2/dotnet/sdk/tags/list?last=" + Older),
            Exact);
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Pinned));
        using var http = new HttpClient(registry);
        using var output = new StringWriter();

        var code = PinsCommand.Execute(["refresh"], workspace.Root, http, output);

        Assert.Equal(0, code);
        Assert.Contains(PinsWorkspace.Stage("10.0", Exact, FakeRegistry.DigestOf(Exact)), workspace.Dockerfile);
    }
}

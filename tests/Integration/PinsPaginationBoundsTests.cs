using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PinsPaginationBoundsTests
{
    private const string Pinned = "10.0.405-alpine3.24-aot";
    private const string Exact = "10.0.406-alpine3.24-aot";

    [Theory]
    [InlineData("https://elsewhere.example/v2/dotnet/sdk/tags/list?last=a")]
    [InlineData("http://mcr.microsoft.com/v2/dotnet/sdk/tags/list?last=a")]
    public void ANextPageOnAnotherHostOrSchemeIsNeverFollowedAndIsAFailure(string link)
    {
        var registry = new PagedRegistry(_ => ([Pinned], link), Exact);

        var (code, before, after) = Refresh(registry);

        Assert.Equal(2, code);
        Assert.Equal(before, after);
        Assert.All(
            registry.Requests,
            uri => Assert.Equal("https://mcr.microsoft.com", uri.GetLeftPart(UriPartial.Authority)));
    }

    [Fact]
    public void APageThatLinksToItselfIsALoopAndAFailure()
    {
        var registry = new PagedRegistry(uri => ([Pinned], uri.PathAndQuery), Exact);

        var (code, before, after) = Refresh(registry);

        Assert.Equal(2, code);
        Assert.Equal(before, after);
    }

    [Fact]
    public void AChainOfNewPagesThatNeverEndsIsStoppedAndIsAFailure()
    {
        var served = 0;
        var registry = new PagedRegistry(_ => ([Pinned], "/v2/dotnet/sdk/tags/list?last=" + served++), Exact);

        var (code, before, after) = Refresh(registry);

        Assert.Equal(2, code);
        Assert.Equal(before, after);
    }

    private static (int Code, string Before, string After) Refresh(PagedRegistry registry)
    {
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Pinned));
        var before = workspace.Dockerfile;
        using var http = new HttpClient(registry);
        using var output = new StringWriter();

        var code = PinsCommand.Execute(["refresh"], workspace.Root, http, output);

        return (code, before, workspace.Dockerfile);
    }
}

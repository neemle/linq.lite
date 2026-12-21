using System.Net;
using System.Text;
using System.Text.Json;

namespace LinqLite.Integration.Tests;

internal sealed class PagedRegistry(Func<Uri, (string[] Tags, string? Link)> pages, string floatingTarget)
    : HttpMessageHandler
{
    private readonly List<Uri> requests = [];

    public IReadOnlyList<Uri> Requests => requests;

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        requests.Add(uri);
        return uri.AbsolutePath.EndsWith("/tags/list", StringComparison.Ordinal) ? Page(uri) : Manifest(uri);
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(Send(request, cancellationToken));
    }

    private HttpResponseMessage Page(Uri uri)
    {
        var (tags, link) = pages(uri);
        var json = JsonSerializer.Serialize(new { name = "dotnet/sdk", tags });
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        if (link is not null)
        {
            response.Headers.TryAddWithoutValidation("Link", $"<{link}>; rel=\"next\"");
        }

        return response;
    }

    private HttpResponseMessage Manifest(Uri uri)
    {
        var tag = uri.AbsolutePath[(uri.AbsolutePath.LastIndexOf('/') + 1)..];
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        var named = tag == "10.0-alpine-aot" ? floatingTarget : tag;
        response.Headers.TryAddWithoutValidation("Docker-Content-Digest", FakeRegistry.DigestOf(named));
        return response;
    }
}

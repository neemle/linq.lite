using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LinqLite.Integration.Tests;

internal sealed class FakeRegistry : HttpMessageHandler
{
    private readonly Dictionary<string, string> digests = [];
    private readonly Dictionary<string, string[]> sent = [];
    private readonly List<(string Channel, string Phase)> channels = [];

    public bool Unreachable { get; set; }

    public string? TagListBody { get; set; }

    public static string DigestOf(string tag)
    {
        return "sha256:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tag))).ToLowerInvariant();
    }

    public void Publish(params string[] tags)
    {
        foreach (var tag in tags)
        {
            digests[tag] = DigestOf(tag);
        }
    }

    public void Point(string floating, string tag)
    {
        digests[floating] = digests[tag];
    }

    public void Answer(string tag, params string[] headerValues)
    {
        digests.TryAdd(tag, DigestOf(tag));
        sent[tag] = headerValues;
    }

    public void Offer(string channel, string phase)
    {
        channels.Add((channel, phase));
    }

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Unreachable)
        {
            throw new HttpRequestException("the registry is unreachable");
        }

        var path = request.RequestUri!.AbsolutePath;
        return path switch
        {
            _ when path.EndsWith("/releases-index.json", StringComparison.Ordinal) => Json(ReleaseIndex()),
            _ when path.EndsWith("/tags/list", StringComparison.Ordinal) => Json(TagListBody ?? TagList()),
            _ => Manifest(path[(path.LastIndexOf('/') + 1)..]),
        };
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(Send(request, cancellationToken));
    }

    private static HttpResponseMessage Json(string text)
    {
        var content = new StringContent(text, Encoding.UTF8, "application/json");
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    }

    private string TagList()
    {
        return JsonSerializer.Serialize(new { name = "dotnet/sdk", tags = digests.Keys.ToArray() });
    }

    private string ReleaseIndex()
    {
        var entries = channels.Select(c => new Dictionary<string, string>
        {
            ["channel-version"] = c.Channel,
            ["support-phase"] = c.Phase,
        });
        return JsonSerializer.Serialize(new Dictionary<string, object> { ["releases-index"] = entries.ToArray() });
    }

    private HttpResponseMessage Manifest(string tag)
    {
        if (!digests.TryGetValue(tag, out var digest))
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        var response = new HttpResponseMessage(HttpStatusCode.OK);
        foreach (var value in sent.TryGetValue(tag, out var chosen) ? chosen : [digest])
        {
            response.Headers.TryAddWithoutValidation("Docker-Content-Digest", value);
        }

        return response;
    }
}

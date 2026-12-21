// Provenance: item LINQ-296, rule 803 pass FULL, round 1.
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PinsMalformedDigestTests
{
    private const string OldTag = "10.0.405-alpine3.24-aot";
    private const string NewTag = "10.0.406-alpine3.24-aot";

    [Fact]
    public void RefreshRejectsMalformedRegistryDigestWithoutChangingDockerfile()
    {
        using var workspace = new PinsWorkspace(
            "10.0.100",
            PinsWorkspace.Stage("10.0", OldTag, FakeRegistry.DigestOf(OldTag)));
        var before = workspace.Dockerfile;

        using var http = new HttpClient(new MalformedDigestRegistry());
        using var output = new StringWriter();

        var code = PinsCommand.Execute(
            new[] { "refresh" }, workspace.Root, http, output);

        Assert.Equal(2, code);
        Assert.Equal(before, workspace.Dockerfile);
    }

    private sealed class MalformedDigestRegistry : HttpMessageHandler
    {
        protected override HttpResponseMessage Send(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith(
                "/tags/list", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "{\"tags\":[\"" + NewTag + "\"]}",
                        Encoding.UTF8,
                        "application/json"),
                };
            }

            var response = new HttpResponseMessage(HttpStatusCode.OK);
            response.Headers.TryAddWithoutValidation(
                "Docker-Content-Digest", "not-a-digest");
            return response;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Send(request, cancellationToken));
        }
    }
}

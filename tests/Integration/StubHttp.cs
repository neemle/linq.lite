using System.Net;

namespace LinqLite.Integration.Tests;

internal sealed class StubHttp(Func<string, int, (HttpStatusCode Status, string Body)> answer) : HttpMessageHandler
{
    public List<string> Asked { get; } = [];

    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        Asked.Add(url);
        var (status, body) = answer(url, Asked.Count);
        return new HttpResponseMessage(status) { Content = new StringContent(body) };
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        return Task.FromResult(Send(request, token));
    }
}

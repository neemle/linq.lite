// Rule 803 review of LINQ-267, FULL pass, round 2.
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class BranchTraversalTests
{
    [Fact]
    public void BranchContainingParentComponentsIsRefusedBeforeAnyFetch()
    {
        var directory = Directory.CreateTempSubdirectory("branch-test").FullName;
        try
        {
            using var handler = new RecordingHandler();
            using var client = new HttpClient(handler);
            var download = new UpstreamDownload(
                client,
                "https://upstream.test/dotnet/runtime",
                TimeSpan.Zero,
                ["Where.cs"]);

            Assert.Throws<InvalidDataException>(
                () => download.Fetch(["main/../../other"], directory));
            Assert.Equal(0, handler.Calls);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("class AlphaIterator\n"),
            });
        }
    }
}

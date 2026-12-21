using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal sealed class PinsRegistry(HttpClient http)
{
    private const string Accept =
        "application/vnd.oci.image.index.v1+json, application/vnd.docker.distribution.manifest.list.v2+json";

    public string Digest(SdkStage stage, string tag)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, $"{Base(stage)}/manifests/{tag}");
        request.Headers.TryAddWithoutValidation("Accept", Accept);
        using var response = http.Send(request);
        response.EnsureSuccessStatusCode();
        return response.Headers.TryGetValues("Docker-Content-Digest", out var values)
            ? values.Single()
            : throw new FormatException($"the registry sent no Docker-Content-Digest for {stage.Repository}:{tag}");
    }

    public IReadOnlyList<string> Tags(SdkStage stage)
    {
        using var response = http.Send(new HttpRequestMessage(HttpMethod.Get, $"{Base(stage)}/tags/list"));
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(response.Content.ReadAsStream());
        var tags = document.RootElement.GetProperty("tags");
        return tags.EnumerateArray().Select(t => t.GetString()!).ToList();
    }

    private static string Base(SdkStage stage)
    {
        return $"https://{stage.Host}/v2/{stage.Repository}";
    }
}

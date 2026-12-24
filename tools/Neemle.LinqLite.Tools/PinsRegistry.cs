using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed class PinsRegistry(HttpClient http)
{
    private const int MaxPages = 200;

    private const string Accept =
        "application/vnd.oci.image.index.v1+json, application/vnd.docker.distribution.manifest.list.v2+json";

    private static readonly Regex DigestForm = new(@"^sha256:[0-9a-f]{64}\z", RegexOptions.CultureInvariant);

    private static readonly Regex NextLink = new(
        @"<(?<target>[^>]*)>\s*;[^,]*\brel=""?next""?",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public string Digest(SdkStage stage, string tag)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, $"{Base(stage)}/manifests/{tag}");
        request.Headers.TryAddWithoutValidation("Accept", Accept);
        using var response = http.Send(request);
        response.EnsureSuccessStatusCode();
        var values = response.Headers.TryGetValues("Docker-Content-Digest", out var sent) ? sent.ToList() : [];
        return values.Count == 1 && DigestForm.IsMatch(values[0])
            ? values[0]
            : throw new FormatException(
                "the registry did not send exactly one Docker-Content-Digest of the form sha256:<64 hex> "
                + $"for {stage.Repository}:{tag}");
    }

    public IReadOnlyList<string> Tags(SdkStage stage)
    {
        var tags = new List<string>();
        var visited = new HashSet<Uri>();
        Uri? page = new($"{Base(stage)}/tags/list");
        while (page is not null)
        {
            if (!visited.Add(page) || visited.Count > MaxPages)
            {
                throw new FormatException(
                    $"the tag list of {stage.Repository} loops or has more than {MaxPages} pages");
            }

            var (names, link) = ReadPage(page);
            tags.AddRange(names);
            page = Resolve(page, link);
        }

        return tags;
    }

    private static Uri? Resolve(Uri current, string? link)
    {
        if (link is null)
        {
            return null;
        }

        var next = new Uri(current, link);
        return next.Scheme == current.Scheme && next.Authority == current.Authority
            ? next
            : throw new FormatException(
                $"the tag list names a next page at {next.Authority}, not at {current.Authority}");
    }

    private (List<string> Names, string? Link) ReadPage(Uri page)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, page);
        using var response = http.Send(request);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(response.Content.ReadAsStream());
        var names = Names(document.RootElement, page);
        var header = response.Headers.TryGetValues("Link", out var sent) ? string.Join(", ", sent) : string.Empty;
        var match = NextLink.Match(header);
        return (names, match.Success ? match.Groups["target"].Value : null);
    }

    private static List<string> Names(JsonElement answer, Uri page)
    {
        try
        {
            return answer.GetProperty("tags").EnumerateArray()
                .Select(tag => tag.GetString() ?? throw new InvalidOperationException("a tag is null"))
                .ToList();
        }
        catch (InvalidOperationException failure)
        {
            throw new FormatException(
                $"the tag list at {page.AbsolutePath} has an unexpected shape: {failure.Message}", failure);
        }
    }

    private static string Base(SdkStage stage)
    {
        return $"https://{stage.Host}/v2/{stage.Repository}";
    }
}

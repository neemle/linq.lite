using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class ReleaseIndex
{
    private const string Url = "https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json";

    public static IReadOnlyList<string> CiChannels(HttpClient http)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Url);
        using var response = http.Send(request);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(response.Content.ReadAsStream());
        var released = Released(document.RootElement);
        return released.Count > 0
            ? new[] { "10.0", released[^1] }.Distinct().ToList()
            : throw new FormatException("no released channel in the releases index");
    }

    private static List<string> Released(JsonElement root)
    {
        try
        {
            return root.GetProperty("releases-index").EnumerateArray()
                .Where(entry => entry.GetProperty("support-phase").GetString() is "active" or "maintenance")
                .Select(entry => entry.GetProperty("channel-version").GetString()!)
                .OrderBy(Version.Parse)
                .ToList();
        }
        catch (Exception failure) when (failure is InvalidOperationException or ArgumentException
            or OverflowException or KeyNotFoundException)
        {
            throw new FormatException($"the releases index has an unexpected shape: {failure.Message}", failure);
        }
    }
}

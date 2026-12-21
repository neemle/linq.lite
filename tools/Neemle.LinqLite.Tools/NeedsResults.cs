using System.Collections.Generic;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class NeedsResults
{
    public static IReadOnlyList<string> NotSuccessful(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ToolFailure("the needs results are not set");
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new ToolFailure("the needs results are not a JSON object");
        }

        var failed = new List<string>();
        var jobs = 0;
        foreach (var job in document.RootElement.EnumerateObject())
        {
            jobs++;
            var result = ResultOf(job.Value);
            if (result != "success")
            {
                failed.Add($"{job.Name}: {result ?? "no result"}");
            }
        }

        return jobs == 0 ? throw new ToolFailure("the needs results name no job") : failed;
    }

    private static string? ResultOf(JsonElement job)
    {
        if (job.ValueKind != JsonValueKind.Object || !job.TryGetProperty("result", out var result))
        {
            return null;
        }

        return result.ValueKind == JsonValueKind.String ? result.GetString() : null;
    }
}

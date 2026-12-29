// One result of the error log a consumer build writes (SARIF 1.0).
using System.Text.Json;

namespace LinqLite.Integration.Tests;

internal sealed record BuildDiagnostic(string Id, int Line, string Message)
{
    public static IReadOnlyList<BuildDiagnostic> Read(string errorLog)
    {
        using var log = JsonDocument.Parse(errorLog);
        return
        [
            .. log.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray()
                .Where(result => result.TryGetProperty("locations", out _))
                .Select(result => new BuildDiagnostic(
                    result.GetProperty("ruleId").GetString()!,
                    result.GetProperty("locations")[0].GetProperty("resultFile").GetProperty("region")
                        .GetProperty("startLine").GetInt32(),
                    result.GetProperty("message").GetString()!)),
        ];
    }
}

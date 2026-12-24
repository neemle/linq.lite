using System.Text.Json;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal sealed class StubRuns(string listing)
{
    public const long ListCall = 0;

    public List<long> Calls { get; } = [];

    public string[] NotFound { get; init; } = [];

    public string[] Failing { get; init; } = [];

    public bool ListingFails { get; init; }

    public static string Page(IEnumerable<string> runs)
    {
        return "{\"total_count\":0,\"workflow_runs\":[" + string.Join(",", runs.Select(Json)) + "]}";
    }

    public ProcessResult Run(ProcessCall call)
    {
        if (call.Arguments.Contains("--paginate"))
        {
            Calls.Add(ListCall);
            return ListingFails ? new ProcessResult(1, "", "gh: listing broke\n") : new ProcessResult(0, listing, "");
        }

        var id = call.Arguments[^1].Split('/')[^1];
        Calls.Add(long.Parse(id, System.Globalization.CultureInfo.InvariantCulture));
        if (NotFound.Contains(id))
        {
            return new ProcessResult(1, "", "gh: Not Found (HTTP 404)\n");
        }

        return Failing.Contains(id)
            ? new ProcessResult(1, "", "gh: Server Error (HTTP 500)\n")
            : new ProcessResult(0, "", "");
    }

    private static string Json(string line)
    {
        var parts = line.Split(' ', 5);
        return $"{{\"created_at\":\"{parts[0]}\",\"id\":{parts[1]},\"status\":\"{parts[2]}\","
            + $"\"workflow_id\":{parts[3]},\"name\":{JsonSerializer.Serialize(parts[4])}}}";
    }
}

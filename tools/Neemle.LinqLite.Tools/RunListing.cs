using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static class RunListing
{
    private static readonly JsonSerializerOptions Quoting =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static IReadOnlyList<WorkflowRun> Read(string listing)
    {
        try
        {
            return Pages(Encoding.UTF8.GetBytes(listing));
        }
        catch (Exception failure) when (failure is JsonException or InvalidOperationException
            or KeyNotFoundException or FormatException)
        {
            throw new ToolFailure($"unparsable run listing, nothing is deleted: {failure.Message}");
        }
    }

    private static List<WorkflowRun> Pages(byte[] bytes)
    {
        var runs = new List<WorkflowRun>();
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { AllowMultipleValues = true });
        while (reader.Read())
        {
            using var page = JsonDocument.ParseValue(ref reader);
            runs.AddRange(page.RootElement.GetProperty("workflow_runs").EnumerateArray().Select(Run));
        }

        return runs;
    }

    private static WorkflowRun Run(JsonElement run)
    {
        var created = Text(run, "created_at", "[0-9T:-]+Z");
        var status = Text(run, "status", "[A-Za-z_]+");
        var name = run.GetProperty("name");
        var quoted = JsonSerializer.Serialize(name.ValueKind == JsonValueKind.Null ? "" : name.GetString(), Quoting);
        if (!PruneSettings.TryInstant(created, out var instant))
        {
            throw new FormatException($"created_at is no instant: {created}");
        }

        return new WorkflowRun(created, Id(run, "id"), status, Id(run, "workflow_id"), quoted[1..^1])
        {
            Instant = instant,
        };
    }

    private static string Text(JsonElement run, string property, string pattern)
    {
        var value = run.GetProperty(property).GetString() ?? "";
        return Regex.IsMatch(value, $@"\A{pattern}\z")
            ? value
            : throw new FormatException($"{property} is unexpected: {JsonSerializer.Serialize(value)}");
    }

    private static string Id(JsonElement run, string property)
    {
        var value = run.GetProperty(property);
        return value.ValueKind == JsonValueKind.Number && value.TryGetUInt64(out var id)
            ? id.ToString(CultureInfo.InvariantCulture)
            : throw new FormatException($"{property} is no id: {value.GetRawText()}");
    }
}

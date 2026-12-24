using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static partial class OracleNeeds
{
    public static void Require(string? needs, IReadOnlyList<string> jobs)
    {
        var failed = NotSuccessful(needs).Concat(Unnamed(needs, jobs)).ToList();
        if (failed.Count > 0)
        {
            throw new ToolFailure($"FAIL not every needed job succeeded: {Described(failed)}");
        }
    }

    private static string Described(IReadOnlyList<string> failed)
    {
        var plain = failed.All(f => KnownFailure().IsMatch(f));
        var text = string.Join("; ", failed);
        return plain ? text : text.Safe();
    }

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_-]*: (failure|cancelled|skipped|no result|not in the needs results)\z")]
    private static partial Regex KnownFailure();

    private static IEnumerable<string> Unnamed(string? needs, IReadOnlyList<string> jobs)
    {
        using var document = JsonDocument.Parse(needs!);
        var root = document.RootElement;
        var absent = jobs.Where(j => !root.TryGetProperty(j, out _));
        return absent.Select(j => $"{j}: not in the needs results").ToList();
    }

    private static IReadOnlyList<string> NotSuccessful(string? needs)
    {
        try
        {
            return NeedsResults.NotSuccessful(needs);
        }
        catch (JsonException failure)
        {
            throw new ToolFailure($"FAIL the needs results are not valid JSON: {failure.Message.Safe()}");
        }
    }
}

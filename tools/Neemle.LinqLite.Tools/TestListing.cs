using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class TestListing
{
    private static readonly string[] Arguments = ["-list", "full/json", "-preEnumerateTheories", "-noColor"];

    public static IReadOnlyList<TestCase> Read(string executable)
    {
        var result = ProcessRunner.Capture(executable, Arguments);
        if (result.ExitCode != 0)
        {
            var tail = string.Join('\n', result.Errors.Split('\n').TakeLast(30));
            throw new ToolFailure($"{executable} listed its tests with exit code {result.ExitCode}\n{tail}");
        }

        return Parse(result.Output);
    }

    public static IReadOnlyList<TestCase> Parse(string output)
    {
        var start = output.IndexOf('[');
        var end = output.LastIndexOf(']');
        if (start < 0 || end < start)
        {
            throw new ToolFailure("the test listing holds no JSON array");
        }

        using var document = JsonDocument.Parse(output[start..(end + 1)]);
        var cases = document.RootElement.EnumerateArray().Select(Case).ToList();
        return cases.Count == 0 ? throw new ToolFailure("the test listing holds no test case") : cases;
    }

    private static TestCase Case(JsonElement element)
    {
        return new TestCase(Text(element, "ID"), Text(element, "DisplayName"));
    }

    private static string Text(JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String
            && value.GetString() is { Length: > 0 } text)
        {
            return text;
        }

        throw new ToolFailure($"a test case of the listing has no {name}");
    }
}

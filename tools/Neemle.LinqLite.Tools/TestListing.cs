using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class TestListing
{
    public const string FixtureTrait = "SharedFixture";

    public const string TurnTrait = "ShardTurn";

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
        var id = Text(element, "ID");
        var name = Text(element, "DisplayName");
        var fixture = Trait(element, name, FixtureTrait, "shared fixture");
        return new TestCase(id, name) { Fixture = fixture, Turn = Turn(element, name) };
    }

    private static int? Turn(JsonElement element, string test)
    {
        var text = Trait(element, test, TurnTrait, "turn");
        if (text is null)
        {
            return null;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var turn)
            ? turn
            : throw new ToolFailure($"{test.Safe()} of the test listing names a turn that is no number");
    }

    private static string? Trait(JsonElement element, string test, string trait, string what)
    {
        if (!element.TryGetProperty("Traits", out var traits) || !traits.TryGetProperty(trait, out var values))
        {
            return null;
        }

        var names = values.EnumerateArray().Select(v => v.GetString()).Distinct().ToList();
        return names is [{ Length: > 0 } only]
            ? only
            : throw new ToolFailure($"{test.Safe()} of the test listing does not name exactly one {what}");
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

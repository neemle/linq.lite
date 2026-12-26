using System;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace Neemle.LinqLite.Tools;

internal static class TrxReader
{
    public static TrxRun Read(string path)
    {
        var document = XDocument.Load(path);
        var results = document.Descendants().Where(e => e.Name.LocalName == "UnitTestResult");
        var escaped = Escaped(document);
        var cases = results.Select(e => Case(e, path, escaped)).ToList();
        var times = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "Times");
        return new TrxRun(cases, times is null ? throw Missing(path, "Times") : Wall(times, path));
    }

    private static bool Escaped(XDocument document)
    {
        var names = document.Descendants().Select(e => (string?)e.Attribute("adapterTypeName"));
        var adapter = names.FirstOrDefault(name => name is not null);
        return adapter is null || adapter.Contains("/xunit.v3/3.", StringComparison.Ordinal);
    }

    private static TrxCase Case(XElement result, string path, bool escaped)
    {
        var name = (string?)result.Attribute("testName") ?? throw Missing(path, "testName");
        var outcome = (string?)result.Attribute("outcome") ?? "";
        var decoded = escaped ? NameEscape.Decode(name) : name;
        return new TrxCase(decoded, Duration(result, outcome, path), outcome, Message(result));
    }

    private static TimeSpan Duration(XElement result, string outcome, string path)
    {
        var text = (string?)result.Attribute("duration");
        return text is null && outcome == TrxCase.NotExecuted
            ? TimeSpan.Zero
            : Parse<TimeSpan>(text ?? throw Missing(path, "duration"), path, TimeSpan.TryParse);
    }

    private static string Message(XElement result)
    {
        var text = result.Descendants().FirstOrDefault(e => e.Name.LocalName == "Message")?.Value ?? "";
        return text.Trim().Split('\n')[0].TrimEnd();
    }

    private static TimeSpan Wall(XElement times, string path)
    {
        var start = (string?)times.Attribute("start") ?? throw Missing(path, "start");
        var finish = (string?)times.Attribute("finish") ?? throw Missing(path, "finish");
        return Parse<DateTimeOffset>(finish, path, DateTimeOffset.TryParse)
            - Parse<DateTimeOffset>(start, path, DateTimeOffset.TryParse);
    }

    private static T Parse<T>(string text, string path, TryParser<T> parser)
    {
        return parser(text, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ToolFailure($"{path.Safe()} holds a time that is not readable");
    }

    private static ToolFailure Missing(string path, string what)
    {
        return new ToolFailure($"{path.Safe()} holds no {what}");
    }

    private delegate bool TryParser<T>(string text, IFormatProvider provider, out T value);
}

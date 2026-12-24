using System.Globalization;
using System.Xml.Linq;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class TrxFixture
{
    private static readonly XNamespace Space = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";

    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static string Write(string directory, string name, TimeSpan wall, IEnumerable<(string, double)> cases)
    {
        var results = cases.Select(c => new XElement(
            Space + "UnitTestResult",
            new XAttribute("testName", c.Item1),
            Duration(TimeSpan.FromSeconds(c.Item2))));
        return Save(Path.Join(directory, name), wall, results);
    }

    // A case that did not run is written without a duration.
    public static string Write(string directory, string name, IEnumerable<TrxCase> cases)
    {
        var results = cases.Select(c => new XElement(
            Space + "UnitTestResult",
            new XAttribute("testName", c.Name),
            new XAttribute("outcome", c.Outcome),
            c.Outcome == TrxCase.NotExecuted ? null : Duration(c.Duration),
            c.Message.Length == 0 ? null : Message(c.Message)));
        return Save(Path.Join(directory, name), TimeSpan.FromSeconds(1), results);
    }

    private static XAttribute Duration(TimeSpan duration) =>
        new("duration", duration.ToString("c", CultureInfo.InvariantCulture));

    private static XElement Message(string text) =>
        new(Space + "Output", new XElement(Space + "ErrorInfo", new XElement(Space + "Message", text)));

    private static string Save(string path, TimeSpan wall, IEnumerable<XElement> results)
    {
        var times = new XElement(
            Space + "Times",
            new XAttribute("start", Start.ToString("o", CultureInfo.InvariantCulture)),
            new XAttribute("finish", (Start + wall).ToString("o", CultureInfo.InvariantCulture)));
        var document = new XDocument(new XElement(Space + "TestRun", times, new XElement(Space + "Results", results)));
        document.Save(path);
        return path;
    }
}

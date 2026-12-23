using System.Globalization;
using System.Xml.Linq;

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
            new XAttribute("duration", TimeSpan.FromSeconds(c.Item2).ToString("c", CultureInfo.InvariantCulture))));
        var times = new XElement(
            Space + "Times",
            new XAttribute("start", Start.ToString("o", CultureInfo.InvariantCulture)),
            new XAttribute("finish", (Start + wall).ToString("o", CultureInfo.InvariantCulture)));
        var document = new XDocument(new XElement(Space + "TestRun", times, new XElement(Space + "Results", results)));
        var path = Path.Join(directory, name);
        document.Save(path);
        return path;
    }
}

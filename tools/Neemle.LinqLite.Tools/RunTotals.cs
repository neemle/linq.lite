using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record RunTotals(int Total, int Errors, int Failed, int Skipped, int NotRun)
{
    public static RunTotals None { get; } = new(0, 0, 0, 0, 0);

    [JsonIgnore]
    public bool Clean => Errors == 0 && Failed == 0 && Skipped == 0 && NotRun == 0;

    public static RunTotals Read(string path)
    {
        var assemblies = XDocument.Load(path).Descendants("assembly").ToList();
        if (assemblies.Count != 1)
        {
            throw new ToolFailure($"{path} holds {assemblies.Count} assembly results, expected one");
        }

        var element = assemblies[0];
        return new RunTotals(
            Count(element, "total"),
            Count(element, "errors"),
            Count(element, "failed"),
            Count(element, "skipped"),
            Count(element, "not-run"));
    }

    public RunTotals Plus(RunTotals other)
    {
        return new RunTotals(
            Total + other.Total,
            Errors + other.Errors,
            Failed + other.Failed,
            Skipped + other.Skipped,
            NotRun + other.NotRun);
    }

    private static int Count(XElement element, string name)
    {
        var text = (string?)element.Attribute(name);
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ToolFailure($"the assembly result has no number in its {name} attribute");
    }
}

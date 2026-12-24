using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReleaseInvariantTests
{
    private static readonly string[] NoElementThrowers =
        ["First", "Last", "FirstPredicate", "LastPredicate", "Single", "SinglePredicate", "ElementAt"];

    public static TheoryData<string> Batches
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var name in ReleaseShapes.Batches())
            {
                data.Add(name);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Batches))]
    public void EveryFailureAtEveryLinkEqualsSystemLinqAndLeavesEveryCarrierFreeWithNothingKept(string batch)
    {
        var shapes = ReleaseShapes.Batch(batch);
        var source = ReleaseInvariantPrograms.Source(shapes);

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.Equal(shapes.Sum(shape => shape.Links + 1), Parity.InterceptorCount(generated));
        Assert.Equal(Outcomes(classic.Output), Outcomes(generated.Output));
        Assert.Equal(Expected(shapes), Comparable(Outcomes(generated.Output).Select(Fault), Expected(shapes)));
        Assert.Equal(
            shapes.Select(shape => shape.Name).ToArray(),
            Probes(generated.Output, "~CARRIERS").Select(line => line.Split(' ')[1]).ToArray());
        Assert.All(Probes(generated.Output, "~CARRIERS"), line => Assert.NotEqual("0", line.Split(' ')[2]));
        AssertNone(Probes(generated.Output, "~LEAK"));
        AssertNone(Probes(generated.Output, "~POOL"));
    }

    private static void AssertNone(string[] violations) =>
        Assert.True(
            violations.Length == 0,
            violations.Length + " violations, first: " + string.Join(" / ", violations.Take(12)));

    private static string[] Outcomes(string output) =>
        [.. Lines(output).Where(line => !line.StartsWith('~'))];

    private static string[] Probes(string output, string kind) =>
        [.. Lines(output).Where(line => line.StartsWith(kind, StringComparison.Ordinal))];

    private static IEnumerable<string> Lines(string output) =>
        output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    private static string[] Comparable(IEnumerable<string> actual, string[] expected) =>
        [.. actual.Select((line, index) => index < expected.Length && Wildcard(expected[index])
            ? string.Join(' ', line.Split(' ').Take(2))
            : line)];

    private static bool Wildcard(string row) => row.Split(' ').Length == 2;

    private static string Fault(string line)
    {
        var parts = line.Split(' ');
        return parts[0] + " " + parts[1] + " " + parts[2];
    }

    private static string[] Expected(IEnumerable<ReleaseShape> shapes) =>
        [.. shapes.SelectMany(Rows)];

    private static IEnumerable<string> Rows(ReleaseShape shape) =>
        Faults(shape).Select(fault => shape.Name + " " + fault + Outcome(shape, fault));

    private static string Outcome(ReleaseShape shape, string fault)
    {
        if (OnlyCompared(fault))
        {
            return string.Empty;
        }

        var seen = fault == "again" ? "warm" : fault;
        var nothing = seen == "empty" || seen.StartsWith("Reject", StringComparison.Ordinal);
        if ((shape.Empties || shape.Seeds) && nothing)
        {
            return shape.Empties ? " threw" : " ok";
        }

        return shape.Stops ? StopperOutcome(shape, seen) : Survives(seen) ? " ok" : " threw";
    }

    // A changed list and a count that cuts or keeps the window have the outcome System.Linq has, whatever it is.
    private static bool OnlyCompared(string fault) =>
        new[] { "Change", "Cut", "Dead" }.Any(kind => fault.StartsWith(kind, StringComparison.Ordinal));

    private static string StopperOutcome(ReleaseShape shape, string fault)
    {
        if (fault == "warm" && shape.Method.StartsWith("Single", StringComparison.Ordinal))
        {
            return " threw";
        }

        if (fault == "warm" || fault == "empty" || fault.StartsWith("Reject", StringComparison.Ordinal))
        {
            return fault == "warm" || !NoElementThrowers.Contains(shape.Terminal) ? " ok" : " threw";
        }

        return fault == "null-root" || fault.StartsWith("Null", StringComparison.Ordinal) ? " threw" : string.Empty;
    }

    private static bool Survives(string fault) =>
        fault == "warm" || fault.StartsWith("Early", StringComparison.Ordinal);

    private static IEnumerable<string> Faults(ReleaseShape shape) =>
    [
        "warm",
        "null-root",
        .. Enumerable.Range(0, shape.Links).SelectMany(link => AtLink(shape.Operators[link], link)),
        .. AtTerminal(shape),
        .. shape.Stops || shape.Empties || shape.Seeds ? StopperFaults(shape) : [],
        .. shape.OverList ? ChangedList(shape) : [],
        .. shape.Terminal == "Sum" ? new[] { "overflow" } : [],
    ];

    private static IEnumerable<string> ChangedList(ReleaseShape shape) =>
    [
        .. Enumerable.Range(0, shape.Links + shape.Delegates).Select(link => "Change@" + link),
        "again",
    ];

    private static IEnumerable<string> StopperFaults(ReleaseShape shape) =>
        ["empty", .. Enumerable.Range(0, shape.Links).Where(link => shape.Operators[link] is 'W' or 'X')
            .Select(link => "Reject@" + link)];

    private static string[] AtTerminal(ReleaseShape shape) =>
        shape.Delegates == 0
            ? []
            : [.. TerminalFaults(shape).Select(fault => fault + "@" + shape.Links), .. AtResult(shape)];

    private static string[] TerminalFaults(ReleaseShape shape) =>
        shape.Folds || shape.Method == "Count"
            ? ["Null", "Throw1", "Throw2"]
            : ["Null", "Throw1", "Throw2", "Early1", "Early2"];

    private static string[] AtResult(ReleaseShape shape) =>
        shape.Selects ? ["Null@" + (shape.Links + 1), "Throw1@" + (shape.Links + 1)] : [];

    private static string[] AtLink(char letter, int link) => letter is 'K' or 'T' or 'A' or 'P' or 'C' or 'L'
        ? ["Throw1@" + link, "Cut@" + link, "Dead@" + link]
        : ["Null@" + link, "Throw1@" + link, "Throw2@" + link];
}

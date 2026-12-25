using Xunit;

namespace LinqLite.Integration.Tests;

public static class ReleaseInvariantTests
{
    private static readonly string[] NoElementThrowers =
        ["First", "Last", "FirstPredicate", "LastPredicate", "Single", "SinglePredicate", "ElementAt"];

    public static TheoryData<string> Batches(int lane) => [.. ParallelLanes.Of(ReleaseShapes.Batches(), lane)];

    public sealed class First
    {
        [Theory]
        [MemberData(nameof(Batches), 0, MemberType = typeof(ReleaseInvariantTests))]
        public void EveryFailureAtEveryLinkEqualsSystemLinqAndLeavesEveryCarrierFreeWithNothingKept(string batch) =>
            Holds(batch);
    }

    public sealed class Second
    {
        [Theory]
        [MemberData(nameof(Batches), 1, MemberType = typeof(ReleaseInvariantTests))]
        public void EveryFailureAtEveryLinkEqualsSystemLinqAndLeavesEveryCarrierFreeWithNothingKept(string batch) =>
            Holds(batch);
    }

    public sealed class Third
    {
        [Theory]
        [MemberData(nameof(Batches), 2, MemberType = typeof(ReleaseInvariantTests))]
        public void EveryFailureAtEveryLinkEqualsSystemLinqAndLeavesEveryCarrierFreeWithNothingKept(string batch) =>
            Holds(batch);
    }

    public sealed class Fourth
    {
        [Theory]
        [MemberData(nameof(Batches), 3, MemberType = typeof(ReleaseInvariantTests))]
        public void EveryFailureAtEveryLinkEqualsSystemLinqAndLeavesEveryCarrierFreeWithNothingKept(string batch) =>
            Holds(batch);
    }

    private static void Holds(string batch)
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
        if ((shape.Empties || shape.Seeds) && Nothing(seen))
        {
            return shape.Empties && Left(shape, seen) == 0 ? " threw" : " ok";
        }

        return shape.Stops ? StopperOutcome(shape, seen) : Survives(seen) ? " ok" : " threw";
    }

    private static bool Nothing(string fault) =>
        fault == "empty" || fault.StartsWith("Reject", StringComparison.Ordinal);

    // An added element outlasts an empty root and the filters ahead of it, so the elements left are counted here.
    private static int Left(ReleaseShape shape, string fault) => Enumerable.Range(0, shape.Links).Aggregate(
        Enumerable.Range(1, fault == "empty" ? 0 : 8),
        (items, link) => Linked(items, shape.Operators[link], fault == "Reject@" + link)).Count();

    private static IEnumerable<int> Linked(IEnumerable<int> items, char letter, bool rejects) => letter switch
    {
        'W' => items.Where(x => !rejects && x % 5 != 0),
        'X' => items.Where((x, at) => !rejects && (x + at) % 7 != 0),
        'S' => items.Select(x => x + 1),
        'Y' => items.Select((x, at) => x + at + 2),
        'K' => items.Skip(1),
        'T' => items.Take(6),
        'P' => items.Prepend(6),
        _ => items.Append(6),
    };

    // A changed list and a count that cuts or keeps the window have the outcome System.Linq has, whatever it is.
    private static bool OnlyCompared(string fault) =>
        new[] { "Change", "Cut", "Dead" }.Any(kind => fault.StartsWith(kind, StringComparison.Ordinal));

    private static string StopperOutcome(ReleaseShape shape, string fault)
    {
        if (fault == "warm")
        {
            return Single(shape) ? " threw" : " ok";
        }

        if (Nothing(fault))
        {
            var left = Left(shape, fault);
            var missed = left == 0 ? NoElementThrowers.Contains(shape.Terminal) : left > 1 && Single(shape);
            return missed ? " threw" : " ok";
        }

        return fault == "null-root" || fault.StartsWith("Null", StringComparison.Ordinal) ? " threw" : string.Empty;
    }

    private static bool Single(ReleaseShape shape) => shape.Method.StartsWith("Single", StringComparison.Ordinal);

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

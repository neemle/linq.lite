using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReleaseInvariantTests
{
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
        Assert.Equal(Expected(shapes), Outcomes(generated.Output).Select(Fault).ToArray());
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

    private static string Fault(string line)
    {
        var parts = line.Split(' ');
        return parts[0] + " " + parts[1] + " " + parts[2];
    }

    private static string[] Expected(IEnumerable<ReleaseShape> shapes) =>
        [.. shapes.SelectMany(Rows)];

    private static IEnumerable<string> Rows(ReleaseShape shape) =>
        Faults(shape).Select((fault, index) => shape.Name + " " + fault + (index == 0 ? " ok" : " threw"));

    private static IEnumerable<string> Faults(ReleaseShape shape) =>
    [
        "warm",
        "null-root",
        .. Enumerable.Range(0, shape.Links).SelectMany(AtLink),
        .. shape.Terminal == "Sum" ? new[] { "overflow" } : [],
    ];

    private static string[] AtLink(int link) => ["Null@" + link, "Throw1@" + link, "Throw2@" + link];
}

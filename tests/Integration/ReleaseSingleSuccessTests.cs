using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReleaseSingleSuccessTests
{
    private const string Sources = """
        static partial class P
        {
            public static int[] One(R r, int value) =>
                r == R.Null ? null! : r == R.Empty ? new int[0] : new[] { value };

            public static List<int> OneList(R r, int value) =>
                r == R.Null ? null! : Current = new List<int>(One(r, value));
        }

        """;

    private static readonly string[] Terminals =
        ["Single", "SingleOrDefault", "SinglePredicate", "SingleOrDefaultPredicate"];

    public static TheoryData<string> Batches
    {
        get
        {
            var data = new TheoryData<string>();
            var single = ReleaseShapes.Batches().Where(name => Terminals.Contains(name.Split('.')[2]));
            foreach (var name in single.Where(name => Answering(name).Length > 0))
            {
                data.Add(name);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Batches))]
    public void ASingleThatAnswersLeavesEveryCarrierFreeWithNothingKept(string batch)
    {
        var shapes = Answering(batch);
        var source = Source(shapes);

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.Equal(shapes.Sum(shape => shape.Links + 1), Parity.InterceptorCount(generated));
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(Outcomes(classic.Output), Outcomes(generated.Output));
        Assert.All(
            shapes,
            shape => Assert.Contains(
                lines,
                line => line.StartsWith(shape.Name + " warm ok ", StringComparison.Ordinal)));
        var carriers = lines.Where(line => line.StartsWith("~CARRIERS", StringComparison.Ordinal)).ToArray();
        Assert.Equal(shapes.Length, carriers.Length);
        Assert.All(carriers, line => Assert.NotEqual("0", line.Split(' ')[2]));
        Assert.DoesNotContain(lines, line => line.StartsWith("~LEAK", StringComparison.Ordinal));
    }

    // A window over one element and a chain with an added one have no single survivor to give; other tests answer
    // Single over them.
    private static ReleaseShape[] Answering(string batch) =>
        [.. ReleaseShapes.Batch(batch).Where(shape => !shape.Windowed && !shape.Adds)];

    private static string[] Outcomes(string output) =>
        [.. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Where(l => !l.StartsWith('~'))];

    private static string Source(IReadOnlyList<ReleaseShape> shapes)
    {
        var text = new StringBuilder(ReleaseInvariantRuntime.Header);
        for (var index = 0; index < shapes.Count; index++)
        {
            text.AppendLine(shapes[index].Registration(index));
        }

        text.AppendLine().Append(ReleaseInvariantRuntime.Support).Append(ReleaseInvariantRuntime.Checks);
        text.Append(Sources);
        for (var index = 0; index < shapes.Count; index++)
        {
            var value = Survivor(shapes[index].Operators);
            text.AppendLine(shapes[index].Declaration(index)
                .Replace("P.Arr(r)", "P.One(r, " + value + ")", StringComparison.Ordinal)
                .Replace("P.Lst(r)", "P.OneList(r, " + value + ")", StringComparison.Ordinal));
        }

        return text.ToString();
    }

    // The Where rejects multiples of five, the index Where of seven; a Select adds one, an index Select two.
    private static int Survivor(string operators) =>
        Enumerable.Range(1, 40).First(value => Enumerable.Range(0, operators.Length)
            .All(link => Passes(operators[link], value + Added(operators[..link]))));

    private static int Added(string operators) => operators.Sum(o => o == 'S' ? 1 : o == 'Y' ? 2 : 0);

    private static bool Passes(char op, int value) => (op != 'W' || value % 5 != 0) && (op != 'X' || value % 7 != 0);
}

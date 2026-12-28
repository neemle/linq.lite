using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRootShapesTests
{
    // Written out, not read from the unit table.
    private static readonly string[] Lambdas = ["Where", "Select"];

    private static readonly string[] Links = ["Where", "Select", "Skip", "Take"];

    private static readonly HashSet<string> Written = [.. RootShapes.All().Select(shape => shape.Key)];

    public static TheoryData<RootKind> Roots => [.. RootTraits.Generators];

    [Theory]
    [MemberData(nameof(Roots))]
    public void EverySequenceOfLinksOverAGeneratedRootStandsWithEveryTerminal(RootKind root)
    {
        var sequences = Enumerable.Range(0, 6).SelectMany(length => Sequences(length, length <= 3 ? Links : Lambdas))
            .ToList();
        var missing = from sequence in sequences
                      from terminal in TerminalForms.Tabled
                      let key = root + ":" + string.Join('.', sequence.Append(terminal.ToString()))
                      where !Written.Contains(key)
                      select key;

        Assert.Equal(1 + 4 + 16 + 64 + 16 + 32, sequences.Count);
        Assert.Empty(missing);
    }

    [Fact]
    public void ARepeatStandsInEveryElementTypeAndARangeMapsToEveryOne()
    {
        var shapes = RootShapes.All();

        foreach (var domain in Domain.Others)
        {
            Assert.Contains(shapes, shape => shape.Root == RootKind.Repeat && shape.At(0) == domain);
        }

        Assert.All(shapes.Where(shape => shape.Root == RootKind.Range), shape => Assert.Equal(Domain.Int, shape.At(0)));
        Assert.Contains(shapes, shape => shape.Root == RootKind.Range && shape.At(1) == Domain.Text);
    }

    private static IEnumerable<string[]> Sequences(int length, string[] links) => length == 0
        ? [[]]
        : Sequences(length - 1, links).SelectMany(prefix => links.Select(link => (string[])[.. prefix, link]));
}

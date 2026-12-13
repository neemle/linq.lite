using LinqLite.Emit;
using Xunit;
using ScenarioShape = (string Root, string Terminal, string Text);

namespace LinqLite.Integration.Tests;

public sealed class OracleScenarioFamilyTests
{
    private static readonly string[] Families = ["Twice", "Nested", "Recursive", "Configuring"];

    private static readonly HashSet<string> Operators = Enum.GetNames<OperatorKind>().ToHashSet(StringComparer.Ordinal);

    private static readonly HashSet<string> Terminals = Enum.GetNames<TerminalKind>().ToHashSet(StringComparer.Ordinal);

    private static readonly HashSet<string> Roots = Enum.GetNames<RootKind>().ToHashSet(StringComparer.Ordinal);

    public static TheoryData<string> FamilyNames => [.. Families];

    public static TheoryData<string> PredicateTerminals =>
    [
        .. Enum.GetNames<TerminalKind>().Where(name => name.EndsWith("Predicate", StringComparison.Ordinal)),
    ];

    [Theory]
    [MemberData(nameof(FamilyNames))]
    public void EveryTerminalOfTheUnitTableHasAShapeOverEachRootInEveryScenarioFamily(string family)
    {
        var shapes = Outer(family);

        foreach (var root in Enum.GetValues<RootKind>())
        {
            foreach (var terminal in Enum.GetValues<TerminalKind>())
            {
                Assert.Contains(
                    shapes,
                    shape => shape.Root == root.ToString() && shape.Terminal == terminal.ToString());
            }
        }
    }

    [Theory]
    [MemberData(nameof(PredicateTerminals))]
    public void EveryPredicateTerminalRunsAfterAWhereAndASelectInEveryScenarioFamilyOverBothRoots(string terminal)
    {
        foreach (var family in Families)
        {
            foreach (var root in Enum.GetValues<RootKind>())
            {
                Assert.Contains(Outer(family), shape => shape.Text == root + ":Where.Select." + terminal);
            }
        }
    }

    [Fact]
    public void TwiceRecursiveAndNestedRunTheSameOuterShapesAndConfiguringRunsTheOnesWithTwoLinks()
    {
        var twice = Texts(Outer("Twice"));

        Assert.NotEmpty(twice);
        Assert.Equal(twice, Texts(Outer("Recursive")));
        Assert.Equal(twice, Texts(Outer("Nested")));
        Assert.Equal(
            twice.Where(text => text[(text.IndexOf(':') + 1)..].Split('.').Count(Operators.Contains) >= 2).ToList(),
            Texts(Outer("Configuring")));
    }

    [Fact]
    public void EveryShapeOfTheNestedFamilyRunsAnInnerChainAroundItsLambda()
    {
        var nested = OracleRecords.Off.Keys.Where(key => key.StartsWith("Nested.", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(nested);
        Assert.All(nested, key => Assert.Contains(".around.", key, StringComparison.Ordinal));
    }

    private static List<ScenarioShape> Outer(string family) =>
    [
        .. OracleRecords.Off.Keys
            .Where(key => key.StartsWith(family + ".", StringComparison.Ordinal))
            .Select(key => Parse(family, key))
            .Distinct()
            .OrderBy(shape => shape.Text, StringComparer.Ordinal),
    ];

    private static List<string> Texts(IEnumerable<ScenarioShape> shapes) => [.. shapes.Select(shape => shape.Text)];

    private static ScenarioShape Parse(string family, string key)
    {
        var parts = key[(family.Length + 1)..].Split('.')[..^1];
        var root = parts[0];
        var chain = parts.Skip(1).TakeWhile(part => part != "around").ToList();
        var terminal = chain.Last(Terminals.Contains);
        Assert.Contains(root, Roots);
        return (root, terminal, root + ":" + string.Join(".", chain));
    }
}

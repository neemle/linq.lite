using System.Text.RegularExpressions;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class OracleTerminalDecisionTests
{
    private static readonly string[] Scenarios = ["Twice", "Nested", "Recursive", "Configuring"];

    private static readonly string[] IEnumerableWhereStates =
    [
        "ArrayIEnumerableWhere",
        "ArrayIEnumerableWhereSelect",
        "ListIEnumerableWhere",
        "ListIEnumerableWhereSelect",
    ];

    public static TheoryData<string, string, string, int> Decisions => new()
    {
        { "AnyPredicate", "decideFirst", "true", 1 },
        { "AnyPredicate", "decideThird", "true", 3 },
        { "AnyPredicate", "decideNever", "false", 5 },
        { "AllPredicate", "decideFirst", "false", 1 },
        { "AllPredicate", "decideThird", "false", 3 },
        { "AllPredicate", "decideNever", "true", 5 },
    };

    [Theory]
    [MemberData(nameof(Decisions))]
    public void EveryShapeWithTheTerminalAnswersAsTheRowArmsItAndCallsThePredicateAsOftenAsItNeeds(
        string terminal,
        string entry,
        string answer,
        int calls)
    {
        var rows = Decided(terminal, entry).ToList();

        Assert.NotEmpty(rows);
        Assert.Equal(Decided(terminal, "n5").Count(), rows.Count);
        Assert.All(rows, row => Assert.Equal(answer, row.Answer));
        Assert.All(rows, row => Assert.Equal(calls, TerminalCalls(row.Calls)));
    }

    [Theory]
    [InlineData("ArrayWhere", "AnyPredicate", "true", "Where0(3) Any1(3) Where0(-2) Where0(7) Any1(7)")]
    [InlineData("ListWhere", "AnyPredicate", "true", "Where0(3) Any1(3) Where0(-2) Where0(7) Any1(7)")]
    [InlineData("ArrayWhere", "AllPredicate", "false", "Where0(3) All1(3) Where0(-2) Where0(7) All1(7)")]
    [InlineData("ListWhere", "AllPredicate", "false", "Where0(3) All1(3) Where0(-2) Where0(7) All1(7)")]
    public void TheTerminalPredicateOfAPlainRowDecidesFromTheElementsAndStopsAtTheDecidingOne(
        string state,
        string terminal,
        string answer,
        string calls)
    {
        Assert.Equal(state + "." + terminal + ".n5\t" + answer + "\t" + calls, Line(state + "." + terminal + ".n5"));
    }

    [Theory]
    [MemberData(nameof(Decisions))]
    public void TheFourIEnumerableWhereStatesCallTheTerminalPredicateAndAnswerBothWays(
        string terminal,
        string entry,
        string answer,
        int calls)
    {
        foreach (var state in IEnumerableWhereStates)
        {
            var parts = Line(state + "." + terminal + "." + entry).Split('\t');

            Assert.Equal(answer, parts[1]);
            Assert.Equal(calls, TerminalCalls(parts[2]));
        }
    }

    private static string Line(string key) => OracleRecords.Off[key];

    private static IEnumerable<(string Answer, string Calls)> Decided(string terminal, string entry) =>
        OracleRecords.Off
            .Where(pair => IsSingleRun(pair.Key, terminal, entry))
            .Select(pair => (pair.Value.Split('\t')[1], pair.Value.Split('\t')[2]));

    private static bool IsSingleRun(string key, string terminal, string entry)
    {
        var parts = key.Split('.');
        return parts[^1] == entry && parts.Contains(terminal) && !Scenarios.Contains(parts[0]);
    }

    private static int TerminalCalls(string calls) => Called().Matches(calls).Count;

    [GeneratedRegex(@"(?:^| )(?:Any|All)\d+\(")]
    private static partial Regex Called();
}

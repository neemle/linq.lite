using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRunnerCanaryTests
{
    private const string Sites = """

        internal static class Canary
        {
            private static int counter;

            private static readonly List<int> Shared = [];

            private static string? previous;

            private static int stamps;

            private static int logged;

            private static int firstVisits;

            private static int lastVisits;

            private static readonly List<int> Scratch = [];

            private static readonly List<int> FirstShared = [];

            private static readonly List<int> LastShared = [];

            public static Row<int[]>[] Rows(string family) =>
            [
                Trace.Row(family + ".a", new int[] { 1 }),
                Trace.Row(family + ".b", new int[] { 2 }),
                Trace.Row(family + ".c", new int[] { 3 }),
            ];

            public static Row<int[]>[] Clean() => Rows("clean");

            public static Row<int[]>[] Leaking() => Rows("leaking");

            public static Row<int[]>[] SharedList() => Rows("shared");

            public static Row<int[]>[] Predecessor() => Rows("after");

            public static Row<int[]>[] Stamped() => Rows("stamp");

            public static Row<int[]>[] Logged() => Rows("logged");

            public static Row<int[]>[] FirstShare() => Rows("first");

            public static Row<int[]>[] LastShare() => Rows("last");

            public static Row<int[]>[] Sparse() => Rows("sparse");

            public static string CleanSite(Row<int[]> row)
            {
                Trace.Reset();
                return Trace.Record(row.Id, Trace.Show(row.Source[0]));
            }

            public static string LeakingSite(Row<int[]> row)
            {
                Trace.Reset();
                counter++;
                return Trace.Record(row.Id, Trace.Show(counter));
            }

            public static string PredecessorSite(Row<int[]> row)
            {
                Trace.Reset();
                var outcome = previous ?? "none";
                previous = row.Id;
                return Trace.Record(row.Id, outcome);
            }

            public static string StampSite(Row<int[]> row)
            {
                Trace.Reset();
                var stamp = ++stamps;
                Trace.Keep(() => Trace.Show(stamp));
                return Trace.Record(row.Id, "same");
            }

            public static string LoggedSite(Row<int[]> row)
            {
                Trace.Reset();
                logged++;
                Trace.Pred("p", logged, true);
                return Trace.Record(row.Id, Trace.Show(logged));
            }

            public static string FirstShareSite(Row<int[]> row)
            {
                Trace.Reset();
                var list = firstVisits++ < 3 ? FirstShared : new List<int>();
                list.Clear();
                list.AddRange(row.Source);
                Trace.Keep(() => Trace.Show(list));
                return Trace.Record(row.Id, Trace.Show(list));
            }

            public static string LastShareSite(Row<int[]> row)
            {
                Trace.Reset();
                var list = lastVisits++ < 3 ? new List<int>() : LastShared;
                list.Clear();
                list.AddRange(row.Source);
                Trace.Keep(() => Trace.Show(list));
                return Trace.Record(row.Id, Trace.Show(list));
            }

            public static string SparseSite(Row<int[]> row)
            {
                Trace.Reset();
                Scratch.Clear();
                Scratch.AddRange(row.Source);
                if (row.Id.EndsWith(".a", StringComparison.Ordinal))
                {
                    Trace.Keep(() => Trace.Show(Scratch));
                }

                return Trace.Record(row.Id, "same");
            }

            public static string SharedListSite(Row<int[]> row)
            {
                Trace.Reset();
                Shared.Clear();
                Shared.AddRange(row.Source);
                Trace.Keep(() => Trace.Show(Shared));
                return Trace.Record(row.Id, Trace.Show(Shared));
            }
        }

        internal static class Program
        {
            private static int Main()
            {
                foreach (var record in Trace.Both<int[]>(Canary.Clean, Canary.CleanSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.Leaking, Canary.LeakingSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.SharedList, Canary.SharedListSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.Predecessor, Canary.PredecessorSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.Stamped, Canary.StampSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.Logged, Canary.LoggedSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.FirstShare, Canary.FirstShareSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.LastShare, Canary.LastShareSite))
                {
                    Console.WriteLine(record);
                }

                foreach (var record in Trace.Both<int[]>(Canary.Sparse, Canary.SparseSite))
                {
                    Console.WriteLine(record);
                }

                return 0;
            }
        }
        """;

    private static readonly IReadOnlyDictionary<string, string> GeneratorOff =
        new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" };

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Records = new(Run);

    private static IReadOnlyDictionary<string, string> Run()
    {
        var usings = "#nullable enable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";
        var result = Harness.Run(usings + "namespace Oracle;\n\n" + Support.Source + Sites, GeneratorOff);
        Assert.Null(result.Failure);
        return result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .ToDictionary(line => line.Split('\t')[0], StringComparer.Ordinal);
    }

    private static string Outcome(string id) => Records.Value[id].Split('\t')[1];

    private static string Line(string id) => Records.Value[id];

    [Fact]
    public void ACleanSiteComesOutOfTheRunnerWithoutTheOrderSuffix()
    {
        var ids = new[] { "clean.a", "clean.b", "clean.c" };

        Assert.Equal(ids, Records.Value.Keys.Where(id => id.StartsWith("clean.", StringComparison.Ordinal)));
        Assert.All(ids, id => Assert.DoesNotContain("!order", Outcome(id), StringComparison.Ordinal));
    }

    [Fact]
    public void ASiteThatLeaksStateFromOneRowToTheNextComesOutOfTheRunnerWithTheOrderSuffixOnEveryRow()
    {
        Assert.Equal("1!order", Outcome("leaking.a"));
        Assert.Equal("2!order", Outcome("leaking.b"));
        Assert.Equal("3!order", Outcome("leaking.c"));
    }

    [Fact]
    public void ASiteThatKeepsAListSharedByItsRowsComesOutOfTheRunnerWithTheOrderSuffixOnTheRowsWhoseKeptListChanged()
    {
        Assert.Equal("[1]", Outcome("shared.a"));
        Assert.Equal("[2]!order", Outcome("shared.b"));
        Assert.Equal("[3]!order", Outcome("shared.c"));
    }

    [Fact]
    public void ASiteThatReportsItsPredecessorComesOutOfTheRunnerWithTheOrderSuffixBecauseTheSecondPassIsReversed()
    {
        Assert.Equal("none!order", Outcome("after.a"));
        Assert.Equal("after.a!order", Outcome("after.b"));
        Assert.Equal("after.b!order", Outcome("after.c"));
    }

    [Fact]
    public void ASiteWhoseKeptClosureShowsADifferentValueOnEachPassComesOutOfTheRunnerWithTheOrderSuffix()
    {
        Assert.Equal("stamp.a\tsame!order\t", Line("stamp.a"));
        Assert.Equal("stamp.b\tsame!order\t", Line("stamp.b"));
        Assert.Equal("stamp.c\tsame!order\t", Line("stamp.c"));
    }

    [Fact]
    public void ASiteWhoseFirstPassSharesAKeptListMarksOnlyTheRowsWhoseListChangedBeforeTheCheck()
    {
        Assert.Equal("[1]!order", Outcome("first.a"));
        Assert.Equal("[2]!order", Outcome("first.b"));
        Assert.Equal("[3]", Outcome("first.c"));
    }

    [Fact]
    public void ASiteWhoseSecondPassSharesAKeptListMarksOnlyTheRowsWhoseListChangedBeforeTheCheck()
    {
        Assert.Equal("[1]", Outcome("last.a"));
        Assert.Equal("[2]!order", Outcome("last.b"));
        Assert.Equal("[3]!order", Outcome("last.c"));
    }

    [Fact]
    public void AMarkedRecordKeepsItsIdAndItsCallLogAndOnlyTheOutcomeGainsTheSuffix()
    {
        Assert.Equal("logged.a\t1!order\tp(1)", Line("logged.a"));
        Assert.Equal("logged.b\t2!order\tp(2)", Line("logged.b"));
        Assert.Equal("logged.c\t3!order\tp(3)", Line("logged.c"));
    }

    [Fact]
    public void AClosureKeptForOneRowIsNotPassedOnToTheRowsThatKeepNothing()
    {
        Assert.Equal("same", Outcome("sparse.a"));
        Assert.Equal("same", Outcome("sparse.b"));
        Assert.Equal("same", Outcome("sparse.c"));
    }
}

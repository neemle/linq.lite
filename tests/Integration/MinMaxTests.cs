using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxTests
{
    private const string Extremes = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var values in new[]
        {
            new int[0],
            [int.MaxValue],
            [int.MinValue],
            [int.MaxValue, int.MaxValue],
            [int.MinValue, int.MinValue],
            [int.MaxValue, int.MinValue, int.MaxValue],
            [0, 0],
        })
        {
            var list = new List<int>(values);
            Show(() => values.Where(x => true).Min());
            Show(() => values.Where(x => true).Max());
            Show(() => list.Select(x => x).Min());
            Show(() => list.Select(x => x).Max());
            Show(() => values.Where(x => x != 0).Skip(1).Min());
            Show(() => list.Where(x => x != 0).Take(1).Max());
        }

        static void Show(Func<int> go)
        {
            try { Console.WriteLine(go()); }
            catch (InvalidOperationException) { Console.WriteLine("empty"); }
        }
        """;

    [Fact]
    public void ExtremeOfTheSeedValuesAnswersAsSystemLinq()
    {
        Assert.NotEqual(0, Parity.InterceptorCount(Parity.Intercepted(Extremes)));
    }

    [Theory]
    [InlineData("W", TerminalKind.Min, "<= ", "Int32.MaxValue")]
    [InlineData("S", TerminalKind.Max, ">= ", "Int32.MinValue")]
    [InlineData("WSKT", TerminalKind.Min, "<= ", "Int32.MaxValue")]
    public void TheExtremeLoopTestsNoFlag(string chain, TerminalKind kind, string compares, string seed)
    {
        var text = Emitter.Emit(EmitterPlans.Build(chain, kind)).Render();

        Assert.DoesNotContain("!found ||", text, StringComparison.Ordinal);
        Assert.Contains(compares, text, StringComparison.Ordinal);
        Assert.Contains(seed, text, StringComparison.Ordinal);
    }

    public static TheoryData<string, bool> Forms
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var method in new[] { "Min", "Max" })
            {
                data.Add(method, false);
                data.Add(method, true);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void EveryChainOfFourLinksGivesWhatSystemLinqGivesForEveryDataSetAndEveryArmedLambda(
        string method,
        bool overList)
    {
        var sites = MinMaxPrograms.Sites();

        var result = Parity.Intercepted(MinMaxPrograms.Source(method, overList));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.NotEqual(0, rows.Count(row => row.EndsWith("|Sequence contains no elements", StringComparison.Ordinal)));
        Assert.NotEqual(0, rows.Count(row => row.EndsWith("|armed", StringComparison.Ordinal)));
        Assert.NotEqual(0, rows.Count(row => row.EndsWith("= " + Extreme(method), StringComparison.Ordinal)));
        var changed = rows.Count(row => row.Contains("Collection was modified", StringComparison.Ordinal));
        Assert.Equal(overList, changed != 0);
    }

    private static string Extreme(string method) =>
        method == "Min" ? int.MinValue.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : int.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

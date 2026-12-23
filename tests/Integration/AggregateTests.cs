using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregateTests
{
    private const string References = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var items = new[] { 3, 1, 2 };
        var kept = new List<int>();
        var same = items.Where(x => x > 0).Aggregate(kept, (all, x) => { all.Add(x); return all; });
        Console.WriteLine(ReferenceEquals(kept, same) + " " + string.Join(",", same));
        var selected = items.Select(x => x).Aggregate(kept, (all, x) => all, all => all);
        Console.WriteLine(ReferenceEquals(kept, selected));
        var none = Array.Empty<int>().Where(x => true).Aggregate(kept, (all, x) => null!);
        Console.WriteLine(ReferenceEquals(kept, none));
        var words = new[] { "b", "a" };
        var first = words.Where(x => true).Aggregate((a, b) => a);
        Console.WriteLine(ReferenceEquals(words[0], first));
        var calls = 0;
        Console.WriteLine(items.Select(x => T("link", x)).Aggregate(Seeded(), (a, x) => T("func", a + x)));
        Console.WriteLine(items.Select(x => T("link", x)).Aggregate(func: (a, x) => a - x, seed: Seeded()));
        Console.WriteLine(Generic(items, 5));
        Console.WriteLine(calls);

        int T(string name, int value)
        {
            Console.WriteLine(name + " " + value);
            return value;
        }

        int Seeded()
        {
            Console.WriteLine("seed " + ++calls);
            return 10;
        }

        string Generic<E>(E[] a, E seed)
        {
            var list = new List<E>();
            var same = a.Where(x => true).Aggregate(list, (all, x) => { all.Add(x); return all; });
            var selected = a.Select(x => x).Aggregate(Seeded(), (n, x) => n + 1, n => new[] { n });
            var kept = a.Where(x => true).Aggregate(seed, (s, x) => s);
            return ReferenceEquals(list, same) + " " + selected[0] + " " + kept;
        }
        """;

    public static TheoryData<string, bool> Forms
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var form in new[] { AggregatePrograms.Func, AggregatePrograms.Seed, AggregatePrograms.Selector })
            {
                data.Add(form, false);
                data.Add(form, true);
            }

            data.Add(AggregatePrograms.Open, false);
            data.Add(AggregatePrograms.Open, true);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void EveryChainGivesWhatSystemLinqGivesForEveryDataSetAndEveryArmedLambda(string form, bool overList)
    {
        var sites = AggregatePrograms.Sites(form);

        var result = Parity.Intercepted(AggregatePrograms.Source(form, overList));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.NotEqual(0, rows.Count(row => row.Contains("|armed ", StringComparison.Ordinal)));
        var empty = rows.Count(row => row.EndsWith("|Sequence contains no elements", StringComparison.Ordinal));
        Assert.Equal(form == AggregatePrograms.Func, empty != 0);
        var changed = rows.Count(row => row.Contains("Collection was modified", StringComparison.Ordinal));
        Assert.Equal(overList, changed != 0);
    }

    [Fact]
    public void TheSeedAndTheAccumulatorComeBackByReferenceAndTheSeedIsEvaluatedOnceWhereSystemLinqDoes()
    {
        var result = Parity.Intercepted(References);

        Assert.Null(result.Failure);
        Assert.StartsWith("True 3,1,2" + Environment.NewLine + "True" + Environment.NewLine + "True", result.Output);
    }
}

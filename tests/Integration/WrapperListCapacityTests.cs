using Xunit;

namespace LinqLite.Integration.Tests;

// The list of an Append, a Prepend or a Concat has the Capacity that System.Linq gives it: sized where the class of
// System.Linq knows its count, grown by Add, AddRange and SetCount where it does not.
public sealed class WrapperListCapacityTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3, 4, 5 };
        var list = new List<int> { 1, 2, 3, 4, 5 };
        int[] more = { 7, 8, 9 };
        var others = new List<int> { 7, 8, 9 };
        foreach (var limit in new[] { 0, 1, 2, 3, 4, 5 })
        {
            Show(array.Where(x => x <= limit).Append(6).ToList());
            Show(array.Where(x => x <= limit).Prepend(6).ToList());
            Show(array.Where(x => x <= limit).Append(6).Append(7).ToList());
            Show(array.Where(x => x <= limit).Prepend(6).Prepend(7).ToList());
            Show(array.Where(x => x <= limit).Prepend(6).Prepend(7).Prepend(8).Prepend(9).Prepend(10).ToList());
            Show(array.Where(x => x <= limit).Append(6).Append(7).Append(8).Append(9).Append(10).ToList());
            Show(array.Where(x => x <= limit).Prepend(6).Append(7).Append(8).ToList());
            Show(array.Where(x => x <= limit).Concat(more).ToList());
            Show(array.Where(x => x <= limit).Concat(others).ToList());
            Show(array.Where(x => x <= limit).Concat(more).Concat(others).ToList());
            Show(array.Where(x => x <= limit).Append(6).Concat(more).ToList());
            Show(array.Where(x => x <= limit).Concat(more).Append(6).ToList());
            Show(array.Where(x => x <= limit).Concat(more).Prepend(6).Append(7).ToList());
            Show(array.Where(x => x <= limit).Select(x => x + 1).Append(6).ToList());
            Show(array.Select((x, i) => x + i).Take(limit).Append(6).ToList());
            Show(array.Select(x => x + limit).Concat(more).Concat(others).ToList());
            Show(array.Take(limit).Append(6).Concat(more).Concat(others).ToList());
            Show(array.Take(limit).Prepend(6).Prepend(7).Concat(more).Concat(more).ToList());
            Show(array.Take(limit).Append(6).Concat(more).Concat(others).Append(7).ToList());
            Show(array.Take(limit).Append(6).Concat(more).Concat(others).Prepend(7).Append(8).ToList());
            Show(list.Where(x => x <= limit).Append(6).ToList());
            Show(list.Where(x => x <= limit).Prepend(6).Prepend(7).Append(8).ToList());
            Show(list.Where(x => x <= limit).Concat(others).ToList());
            Show(list.Where(x => x <= limit).Concat(more).Concat(others).ToList());
            Show(list.Select(x => x + limit).Concat(more).Concat(others).ToList());
            Show(list.Take(limit).Append(6).Concat(more).Concat(others).ToList());
            Show(list.Take(limit).Prepend(6).Concat(others).Concat(others).Append(7).ToList());
            Show(array.Take(limit).Append(6).ToList());
            Show(array.Take(limit).Prepend(6).Append(7).ToList());
            Show(array.Take(limit).Concat(more).ToList());
            Show(array.Take(limit).Concat(more).Concat(others).ToList());
            Show(array.Take(limit).Append(6).Concat(more).ToList());
            Show(array.Take(limit).Concat(more).Concat(others).Append(6).ToList());
            Show(array.Select(x => x + 1).Take(limit).Append(6).ToList());
            Show(list.Take(limit).Append(6).ToList());
            Show(list.Take(limit).Concat(others).Prepend(6).ToList());
            Show(list.Select(x => x + 1).Take(limit).Prepend(6).Prepend(7).ToList());
            Show(array.Append(6).Where(x => x <= limit).ToList());
            Show(array.Concat(more).Select(x => x + limit).ToList());
        }

        Show(array.Append(6).ToList());
        Show(list.Prepend(6).ToList());
        Show(array.Concat(others).ToList());
        Show(list.Concat(more).ToList());
        Show(new List<int>().Append(6).ToList());
        Show(new List<int>().Concat(new List<int>()).ToList());
        Show(array.Append(6).Concat(more).Concat(others).ToList());
        Show(list.Prepend(6).Concat(more).Concat(others).ToList());

        static void Show(List<int> values) => Console.WriteLine(string.Join(",", values) + " of " + values.Capacity);
        """;

    private const string GenericSite = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var items in new[] { new int[0], new[] { 3 }, new[] { 1, 2, 3, 4, 5 } })
        {
            G.Show(items, x => x * 2, 6);
            G.Show(items, x => "" + x, "6");
        }

        static class G
        {
            public static void Show<T, TResult>(T[] array, Func<T, TResult> selector, TResult value)
            {
                var list = new List<T>(array);
                Write(array.Select(selector).Append(value).ToList());
                Write(array.Select(selector).Prepend(value).ToList());
                Write(list.Select(selector).Append(value).ToList());
                Write(list.Select(selector).Prepend(value).ToList());
                Write(array.Select(selector).Select(x => x).Append(value).ToList());
                Write(array.Where(x => true).Select(selector).Append(value).ToList());
                Write(array.Select(selector).Where(x => true).Prepend(value).ToList());
                Write(list.Where(x => true).Append(array.Length > 0 ? array[0] : default!).ToList());
            }

            private static void Write<T>(List<T> values) =>
                Console.WriteLine(string.Join(",", values) + " of " + values.Capacity);
        }
        """;

    [Fact]
    public void AValueAddedAtAGenericSiteGivesTheCapacityOfSystemLinq()
    {
        Parity.Intercepted(GenericSite);

        var entries = ReportReader.Chains(Harness.Report(GenericSite).Report);
        string[] written =
        [
            "Select.Append.ToList", "Select.Prepend.ToList", "Select.Select.Append.ToList",
            "Where.Select.Append.ToList", "Select.Where.Prepend.ToList", "Where.Append.ToList",
        ];
        Assert.All(written, chain => Assert.Contains(entries, entry => entry.Chain == chain));
        Assert.All(entries.Where(entry => written.Contains(entry.Chain)), entry => Assert.Empty(entry.Reason));
    }

    [Fact]
    public void TheElementsAndTheCapacityAreThoseOfSystemLinq()
    {
        Parity.Intercepted(Program, left: ["Select.Take.Append.ToList LinkOutsideUnitTable"]);

        var entries = ReportReader.Chains(Harness.Report(Program).Report);
        string[] grown =
        [
            "Where.Append.ToList", "Where.Concat.ToList", "Where.Concat.Concat.ToList", "Append.Concat.Concat.ToList",
        ];
        Assert.All(grown, chain => Assert.Contains(entries, entry => entry.Chain == chain));
        var taken = entries.Where(entry => grown.Contains(entry.Chain));
        Assert.All(taken, entry => Assert.Equal(string.Empty, entry.Reason));
    }
}

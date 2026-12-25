using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementAtListFailureTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var numbers = new List<int> { 1, 2, 3, 4 };
        var words = new List<string> { "a", "bb", "ccc" };
        foreach (var index in new[] { int.MinValue, -1, 0, 1, 2, 3, 4, int.MaxValue })
        {
            T.Run("select " + index, () => numbers.Select(x => T.Log("s", x)).ElementAt(index));
            T.Run("where " + index, () => numbers.Where(x => T.Log("w", x) > 1).ElementAt(index));
            T.Run("where select " + index, () => numbers.Where(x => T.Log("w", x) > 1)
                .Select(x => T.Log("s", x)).ElementAt(index));
            T.Run("select where " + index, () => numbers.Select(x => T.Log("s", x))
                .Where(x => T.Log("w", x) > 2).ElementAt(index));
            T.Run("words " + index, () => words.Where(x => T.Log("w", x).Length > 1)
                .Select(x => T.Log("s", x)).ElementAt(index));
            T.Run("generic " + index, () => G.At(numbers, x => T.Log("w", x) > 2, index));
            T.Run("or default " + index, () => numbers.Where(x => T.Log("w", x) > 1).ElementAtOrDefault(index));
        }

        static class G
        {
            public static TItem At<TItem>(List<TItem> items, Func<TItem, bool> keep, int index) =>
                items.Where(keep).ElementAt(index);
        }

        static class T
        {
            public static TItem Log<TItem>(string lambda, TItem item)
            {
                Console.Write(lambda + ":" + item + " ");
                return item;
            }

            public static void Run<TResult>(string label, Func<TResult> go)
            {
                Console.Write(label + " | ");
                try { Console.WriteLine("= " + go()); }
                catch (ArgumentOutOfRangeException e)
                {
                    Console.WriteLine("! " + e.GetType().FullName + " | " + e.ParamName + " | " + e.Message);
                }
            }
        }
        """;

    [Fact]
    public void An_element_at_over_a_list_runs_and_fails_the_same_way_as_system_linq()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal(classic.Output, generated.Output);
        Assert.Contains("| index |", generated.Output, StringComparison.Ordinal);
    }
}

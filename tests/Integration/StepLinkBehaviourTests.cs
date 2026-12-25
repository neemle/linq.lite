using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StepLinkBehaviourTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var numbers = new[] { 1, 2, 3, 4, 5 };
        var list = new List<int>(numbers);
        for (var round = 0; round < 3; round++)
        {
            G.Show("array", numbers, x => x > 1);
            G.Show("list", list.ToArray(), x => x > 2);
            Console.WriteLine(string.Join(",", G.Held(list, x => x + 1, x => x > 2, x => x * 2)));
            Console.WriteLine(string.Join(",", G.Held(list, x => "v" + x, x => x.Length > 1, x => x + "!")));
        }

        static class G
        {
            public static void Show<T>(string label, T[] items, Func<T, bool> keep) => Console.WriteLine(
                label + " " + items.Select(x => x).Where(keep).Count() + " "
                + string.Join(",", items.Select(x => x).Where(keep).Select(x => x).ToList()));

            public static List<TOut> Held<TIn, TOut>(
                List<TIn> items,
                Func<TIn, TOut> map,
                Func<TOut, bool> keep,
                Func<TOut, TOut> again) => items.Select(map).Where(keep).Select(again).ToList();
        }
        """;

    [Fact]
    public void A_generic_chain_that_links_further_steps_gives_what_system_linq_gives()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Contains(
            generated.GeneratedSources, source => source.Contains("class Step<T>", StringComparison.Ordinal));
        Assert.Equal(classic.Output, generated.Output);
    }
}

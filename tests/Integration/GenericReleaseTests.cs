using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericReleaseTests
{
    private const string Probe = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Reflection;

        int[] a = { 1, 2, 3 };
        Func<int, bool> p = x => x > 1;
        Func<int, int> f = x => x * 2;
        try { Console.WriteLine(G.Run(a, p, f, CHAIN)); }
        catch (ArgumentNullException e) { Console.WriteLine("ANE " + e.ParamName); }
        var types = typeof(G).Assembly.GetTypes();
        foreach (var name in new[] { "Prefix`1", "Carrier`2", "Tail2`2", "Tail3`2" })
        {
            var open = types.SingleOrDefault(t => t.Name.EndsWith(name));
            if (open is null) continue;
            var closed = open.MakeGenericType(Enumerable.Repeat(typeof(int), open.GetGenericArguments().Length).ToArray());
            var slot = closed.GetField("t_free", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);
            Console.WriteLine(name + " " + (slot is not null));
            if (slot is null) continue;
            foreach (var field in closed.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).OrderBy(x => x.Name))
                Console.WriteLine("  " + field.Name + " " + (field.GetValue(slot) is null));
        }

        static class G
        {
            public static int Run<T>(T[] a, Func<T, bool> p, Func<T, int> f, Func<int, int> g)
                => a.Where(p).Select(f).Select(g).Sum();
        }
        """;

    [Fact]
    public void ANullSelectorAtALaterLinkReturnsEveryCarrierBeforeItToItsFreeSlotWithNoReferenceKept()
    {
        var source = Probe.Replace("CHAIN", "(Func<int, int>)null!", StringComparison.Ordinal);

        var generated = Harness.Run(source);

        Assert.Null(generated.Failure);
        Assert.Equal(
            Lines(
                "ANE selector",
                "Prefix`1 True",
                "  _source True",
                "  _where0 True",
                "Carrier`2 True",
                "  _select1 True",
                "  _source True",
                "  _where0 True",
                "Tail2`2 False"),
            generated.Output);
    }

    [Fact]
    public void ACompletedChainReturnsItsCarriersToTheirFreeSlots()
    {
        var source = Probe.Replace("CHAIN", "x => x + 1", StringComparison.Ordinal);

        var generated = Harness.Run(source);

        Assert.Null(generated.Failure);
        Assert.Contains("Carrier`2 True" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
        Assert.Contains("Tail2`2 True" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
        Assert.Contains("Prefix`1 True" + Environment.NewLine, generated.Output, StringComparison.Ordinal);
    }

    private static string Lines(params string[] lines) =>
        string.Concat(lines.Select(line => line + Environment.NewLine));
}

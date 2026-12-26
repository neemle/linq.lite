using Xunit;

namespace LinqLite.Integration.Tests;

// Shapes whose generated code did not compile, or compiled with a warning, in a consumer (LINQ-535 to LINQ-538).
public sealed class ConsumerCompileTests
{
    private const string Lists = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        List<int> numbers = new() { 3, 1, 4, 1, 5 };
        List<string?> words = new() { "a", null, "ccc" };
        Console.WriteLine(numbers.Where(x => x > 1).Select(x => x * 2).Sum());
        Console.WriteLine(numbers.Select(x => x + 1).Count());
        Console.WriteLine(string.Join(",", numbers.Where(x => x > 1).ToList()));
        Console.WriteLine(words.Where(w => w is not null).Select(w => w!.Length).Max());
        Console.WriteLine(G.Count(words) + " " + G.Has(numbers, 4) + " " + G.Has(words, "b"));
        try
        {
            Console.WriteLine(G.Count<string>(null!));
        }
        catch (ArgumentNullException e)
        {
            Console.WriteLine(e.ParamName);
        }

        static class G
        {
            public static int Count<T>(List<T> a) => a.Where(x => x is not null).Count();

            public static bool Has<T>(List<T> a, T v) => a.Where(x => x is not null).Contains(v);
        }
        """;

    private const string Windows = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] data = { 3, 1, 4, 1, 5, 9, 2, 6 };
        List<int> list = new(data);
        Console.WriteLine(data.Skip(2).Select(x => x * 2).Any());
        Console.WriteLine(data.Take(^4..^1).First());
        Console.WriteLine(list.Select(x => x + 1).Take(^4..).First());
        Console.WriteLine(data.Select(x => x + 1).Take(^4..).Sum());
        Console.WriteLine(list.Select(x => x + 1).Take(2..).Sum());
        """;

    private const string Kept = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Local[] locals = { new(7), new(8) };
        var text = Rows.Run();
        foreach (var one in locals.Select(x => x).ToArray())
        {
            text += one.V;
        }

        foreach (var one in locals.Select(x => x).ToList())
        {
            text += one.V;
        }

        Console.WriteLine(text);

        static class Rows
        {
            public static string Run()
            {
                Hidden[] a = { new(1), new(2), new(3) };
                List<Hidden> l = new(a);
                var pairs = new[] { new { V = 4 }, new { V = 5 } };
                var text = string.Empty;
                foreach (var one in a.Select(x => x).ToArray())
                {
                    text += one.V;
                }

                foreach (var one in l.Select(x => x).ToList())
                {
                    text += one.V;
                }

                foreach (var one in l.Select(x => x).ToArray())
                {
                    text += one.V;
                }

                foreach (var one in a.Where(x => x.V > 1).Select(x => x).ToArray())
                {
                    text += one.V;
                }

                foreach (var one in pairs.Select(x => x).ToList())
                {
                    text += one.V;
                }

                return text + a.Skip(3).Select(x => x).ToArray().Length + pairs.Select(x => x).ToArray().Length;
            }

            private sealed class Hidden(int v)
            {
                public int V => v;
            }
        }

        file sealed class Local(int v)
        {
            public int V => v;
        }
        """;

    private const string KeptOverLists = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        List<Local> locals = Lists.Of<Local>(new(7), new(8));
        var pairs = Lists.Of(new { V = 4 }, new { V = 5 });
        var text = Rows.Run();
        foreach (var one in locals.Select(x => x).ToArray())
        {
            text += one.V;
        }

        foreach (var one in locals.Select(x => x).ToList())
        {
            text += one.V;
        }

        foreach (var one in pairs.Select(x => x).ToArray())
        {
            text += one.V;
        }

        foreach (var one in pairs.Select(x => x).ToList())
        {
            text += one.V;
        }

        Console.WriteLine(text);

        static class Lists
        {
            public static List<T> Of<T>(params T[] items) => new(items);
        }

        static class Rows
        {
            public static string Run()
            {
                Hidden[] a = { new(1), new(2), new(3) };
                var text = string.Empty;
                foreach (var one in a.Select(x => x).ToList())
                {
                    text += one.V;
                }

                return text;
            }

            private sealed class Hidden(int v)
            {
                public int V => v;
            }
        }

        file sealed class Local(int v)
        {
            public int V => v;
        }
        """;

    private const string Placeholder = """
        using System;
        using System.Linq;

        Console.WriteLine(G.Made(new[] { 1, 2, 3 }) + " " + G.Made(new[] { "a" }) + " " + G.Made(new object[0]));

        static class G
        {
            public static int Made<TUnwritten0>(TUnwritten0[] a) => a.Select(x => new { x })@END@;
        }
        """;

    private const string PlaceholderAlone = """
        using System;
        using System.Linq;

        Console.WriteLine(G.Kept(new[] { 1, 2, 3 }) + " " + G.Kept(new[] { "a", null }));

        static class G
        {
            public static int Kept<TUnwritten0>(TUnwritten0[] a) =>
                a.Where(x => x is not null).Select(x => x).ToArray().Length;
        }
        """;

    [Fact]
    public void AListChainOnASharedShapeCompilesWithNoWarningAndStillRejectsANullSource()
    {
        var result = Parity.Intercepted(Lists);

        Assert.Contains("source", result.Output, StringComparison.Ordinal);
    }

    // The first line printed is the size switch; a second lambda that is never made shows where the source was
    // rejected (LINQ-535).
    private const string NullLists = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on);
        Console.WriteLine(on);
        List<int> none = null!;
        Run(() => none.Where(Made.Test()).Select(Made.Map()).Sum());
        Run(() => none.Select(Made.Map()).Where(Made.Test()).Count());
        Run(() => none.Where(Made.Test()).ToList().Count);
        Run(() => G.Sum(none));

        static void Run(Func<int> chain)
        {
            try
            {
                Console.WriteLine(chain());
            }
            catch (ArgumentNullException e)
            {
                Console.WriteLine(e.ParamName);
            }
        }

        static class Made
        {
            public static Func<int, bool> Test()
            {
                Console.Write("test ");
                return x => x > 0;
            }

            public static Func<int, int> Map()
            {
                Console.Write("map ");
                return x => x * 2;
            }
        }

        static class G
        {
            public static int Sum<T>(List<T> items) => items.Where(x => x is not null).Select(x => 1).Sum();
        }
        """;

    [Fact]
    public void ANullListSourceUnderTheSizeSwitchIsRejectedAtTheFirstLinkAsSystemLinqRejectsIt()
    {
        var chains = ReportReader.Chains(Harness.Report(NullLists).Report);

        Assert.Equal(4, chains.Count(chain => chain.Outcome == "Intercepted"));
        SizeOptHost.AssertSame(NullLists);
    }

    [Fact]
    public void AWindowThatAnswersInItsFirstPassCompilesWithNoWarning() => Parity.Intercepted(Windows);

    [Fact]
    public void ASelectThatKeepsACarriedTypeFillsItsArrayAndItsList()
    {
        var result = Parity.Intercepted(Kept);

        Assert.Equal("1231231232345027878", result.Output.Trim());
    }

    [Fact]
    public void ASelectThatKeepsACarriedTypeFillsOverAListRootAndAnArrayToo()
    {
        var result = Parity.Intercepted(KeptOverLists);

        Assert.Equal("12378784545", result.Output.Trim());
        Assert.Equal(10, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData(".ToArray().Length")]
    [InlineData(".ToList().Count")]
    [InlineData(".Count()")]
    public void ASiteParameterNamedAsACarriedPlaceholderKeepsSystemLinq(string end) =>
        Parity.Untouched(Placeholder.Replace("@END@", end, StringComparison.Ordinal));

    [Fact]
    public void ASiteParameterNamedAsAPlaceholderWithNoCarriedTypeIsIntercepted() =>
        Parity.Intercepted(PlaceholderAlone);
}

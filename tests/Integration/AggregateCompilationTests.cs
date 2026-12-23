using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregateCompilationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        #pragma warning disable CS0618
        string?[] maybe = { null, "x", "yy" };
        string[] plain = { "a", "bb" };
        (int a, int b)[] named = { (1, 2), (3, 4) };
        (int c, int d)[] other = { (5, 6), (7, 8) };
        Func<int, int>[] delegates = { x => x + 1, x => x * 2 };
        var list = new List<string?>(maybe);

        Console.WriteLine(maybe.Where(s => true).Aggregate((a, b) => a + b));
        Console.WriteLine(plain.Where(s => true).Aggregate((a, b) => a + b));
        Console.WriteLine(named.Where(p => true).Aggregate((a, b) => (a.a + b.a, a.b + b.b)).a);
        Console.WriteLine(other.Where(p => true).Aggregate((a, b) => (a.c + b.c, a.d + b.d)).c);
        Console.WriteLine(named.Select(p => p).Aggregate((n: 0, s: ""), (t, p) => (t.n + p.a, t.s + p.b)).s);
        Console.WriteLine(named.Select(p => p).Aggregate((0, ""), (t, p) => (t.Item1 + p.a, t.Item2)).Item1);
        Console.WriteLine(list.Select(s => s).Aggregate((string?)null, (t, s) => t + s) ?? "null");
        Console.WriteLine(list.Select(s => s).Aggregate("", (t, s) => t + s, t => (string?)t));
        Console.WriteLine(plain.Where(s => true).Aggregate((int?)null, (n, s) => (n ?? 0) + s.Length));
        Console.WriteLine(plain.Where(s => true).Aggregate(0L, (n, s) => n + s.Length, n => (decimal)n));
        Console.WriteLine(plain.Where(s => true).Aggregate(new Dictionary<string, List<int>>(),
            (map, s) => { map[s] = new List<int> { s.Length }; return map; }, map => map.Count));
        Console.WriteLine(plain.Select(s => s).Aggregate((Func<int>)(() => 0), (f, s) => () => f() + s.Length)());
        Console.WriteLine(delegates.Where(f => true).Aggregate((f, g) => x => g(f(x)))(3));
        Console.WriteLine(delegates.Select(f => f).Aggregate(1, (n, f) => f(n)));
        Console.WriteLine(plain.Where(s => true).@Aggregate((a, b) => b + a));
        Console.WriteLine(plain.Select(s => (object)s).Aggregate((a, b) => b));

        Console.WriteLine(Generic.Fold(maybe, (a, b) => a + b));
        Console.WriteLine(Generic.Fold(plain, (a, b) => a + b));
        Console.WriteLine(Generic.Count(maybe));
        Console.WriteLine(Generic.Count(named));
        Console.WriteLine(Generic.Named(named));
        Console.WriteLine(Generic.Other(other));
        Console.WriteLine(Generic.Maybe(maybe));
        Console.WriteLine(Generic.Plain(plain));
        Console.WriteLine(Generic.Open(plain, "s"));
        Console.WriteLine(Generic.Fold(new Old[] { new Old(), new Old() }, (a, b) => b).Value);
        Console.WriteLine(Generic.Count(new List<Old> { new Old() }));
        Console.WriteLine(Generic.Kept(new Old[] { new Old() }, new Old()).Value);
        #pragma warning restore CS0618

        [Obsolete("old")]
        class Old
        {
            public int Value => 3;
        }

        static class Generic
        {
            public static T Fold<T>(T[] items, Func<T, T, T> f) => items.Select(x => x).Aggregate(f);

            public static int Count<T>(T[] items) => items.Select(x => x).Aggregate(0, (n, x) => n + 1);

            public static int Count<T>(List<T> items) => items.Where(x => true).Select(x => x).Aggregate(
                0, (n, x) => n + 1, n => n);

            public static (int sum, string text) Named<T>(T[] items) =>
                items.Select(x => x).Aggregate((sum: 0, text: ""), (t, x) => (t.sum + 1, t.text + x));

            public static (int first, string rest) Other<T>(T[] items) =>
                items.Select(x => x).Aggregate((first: 0, rest: ""), (t, x) => (t.first + 2, t.rest + x));

            public static string? Maybe<T>(T[] items) =>
                items.Select(x => x).Aggregate((string?)null, (t, x) => t + x);

            public static string Plain<T>(T[] items) => items.Select(x => x).Aggregate("", (t, x) => t + x);

            public static T Open<T>(T[] items, T seed) => items.Where(x => true).Aggregate(seed, (t, x) => x);

            public static T Kept<T>(T[] items, T seed) => items.Where(x => true).Aggregate(seed, (t, x) => t, t => t);
        }
        """;

    [Theory]
    [InlineData("enable")]
    [InlineData("disable")]
    public void AccumulatorTypesAndSpellingsCompileInOneProgramWithoutADiagnosticAndAnswerAsSystemLinq(string nullable)
    {
        var mode = "-p:Nullable=" + nullable;
        var annotations = "-p:NoWarn=" + (nullable == "enable" ? string.Empty : "CS8632");

        var classic = ConsumerBuild.Run(Program, mode, annotations, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Program, mode, annotations, "-p:LinqLiteEnabled=true");

        TestContext.Current.TestOutputHelper?.WriteLine(classic.BuildLog + classic.Output);
        Assert.Equal(0, classic.ExitCode);
        TestContext.Current.TestOutputHelper?.WriteLine(generated.BuildLog + generated.Output);
        Assert.Equal(0, generated.ExitCode);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
    }
}

using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShapeIdentityTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        ROOT a = VALUE;
        ROOT none = null!;
        var p1 = T.Test("p1", x => x > 1);
        var p2 = T.Test("p2", x => x % 2 == 1);
        var q1 = T.Test("q1", x => x < 5);
        var q2 = T.Test("q2", x => x > 0);
        var bad = T.Test("bad", x => x == 3 ? throw new InvalidOperationException("boom") : true);
        Func<int, bool> no = null!;

        T.Run("first", () => First(a, p1, q1));
        T.Run("second", () => Second(a, p2, q2));
        T.Run("null source", () => First(none, p1, q1));
        T.Run("second", () => Second(a, p2, q2));
        T.Run("null first argument", () => First(a, no, q1));
        T.Run("second", () => Second(a, p2, q2));
        T.Run("null last argument", () => First(a, p1, no));
        T.Run("second", () => Second(a, p2, q2));
        T.Run("throwing first argument", () => First(a, bad, q1));
        T.Run("second", () => Second(a, p2, q2));
        T.Run("first", () => First(a, p1, q1));
        T.Run("throwing last argument", () => Second(a, p2, bad));
        T.Run("first", () => First(a, p1, q1));
        T.Run("second", () => Second(a, p2, q2));

        static object First(ROOT a, Func<int, bool> p, Func<int, bool> q) => CHAIN;

        static object Second(ROOT a, Func<int, bool> p, Func<int, bool> q) => CHAIN;

        static class T
        {
            public static Func<int, bool> Test(string name, Func<int, bool> test) =>
                x => { Console.WriteLine(name + " " + x); return test(x); };

            public static void Run(string label, Func<object> call)
            {
                try
                {
                    var result = call();
                    Console.WriteLine(label + " = " + (result is List<int> list ? string.Join(",", list) : result));
                }
                catch (Exception e)
                {
                    Console.WriteLine(label + " threw " + e.GetType().FullName + "|"
                        + (e as ArgumentException)?.ParamName + "|" + e.Message);
                }
            }
        }
        """;

    private const string Generic = """

        static class G
        {
            public static int Count<TItem>(TItem[] a, Func<TItem, bool> p, Func<TItem, bool> q) =>
                a.Where(p).Where(q).Count();

            public static int Other<TValue>(TValue[] a, Func<TValue, bool> p, Func<TValue, bool> q) =>
                a.Where(p).Where(q).Count();
        }
        """;

    [Theory]
    [InlineData("int[]", "a.Where(p).Where(q).Count()")]
    [InlineData("List<int>", "a.Where(p).Where(q).ToList()")]
    [InlineData("int[]", "a.Where(p).Count(q)")]
    [InlineData("List<int>", "a.Where(p).Where(q).Last()")]
    public void TwoSitesOfOneShapeCallTheirOwnLambdasAsSystemLinqDoes(string root, string chain)
    {
        var value = root == "int[]" ? "{ 1, 2, 3, 4, 5 }" : "new() { 1, 2, 3, 4, 5 }";

        var result = Parity.Intercepted(Source(root, value, chain));

        Assert.Single(result.GeneratedSources);
        Assert.Null(result.Failure);
    }

    [Fact]
    public void TwoGenericSitesOfOneShapeCallTheirOwnLambdasAsSystemLinqDoes()
    {
        var source = Source("int[]", "{ 1, 2, 3, 4, 5 }", "a.Length")
            .Replace("Func<int, bool> q) => a.Length;", "Func<int, bool> q) => NEXT;", StringComparison.Ordinal);
        source = ReplaceFirst(source, "NEXT", "G.Count(a, p, q)").Replace("NEXT", "G.Other(a, p, q)") + Generic;

        var result = Parity.Intercepted(source);

        var shared = Assert.Single(result.GeneratedSources);
        Assert.Equal(2, GeneratedShapes.Slots(shared));
    }

    private static string Source(string root, string value, string chain) => Program
        .Replace("ROOT", root, StringComparison.Ordinal)
        .Replace("VALUE", value, StringComparison.Ordinal)
        .Replace("CHAIN", chain, StringComparison.Ordinal);

    private static string ReplaceFirst(string text, string old, string value)
    {
        var at = text.IndexOf(old, StringComparison.Ordinal);
        return text[..at] + value + text[(at + old.Length)..];
    }
}

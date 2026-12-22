using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxCompilationTests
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
        var list = new List<string?>(maybe);
        Console.WriteLine(maybe.Select(s => (s ?? "d").Length).Min());
        Console.WriteLine(plain.Select(s => s.Length).Min());
        Console.WriteLine(maybe.Select(s => (s ?? "d").Length).Max());
        Console.WriteLine(plain.Select(s => s.Length).Max());
        Console.WriteLine(list.Select(s => (s ?? "d").Length).Max());
        Console.WriteLine(named.Select(p => p.a + p.b).Min());
        Console.WriteLine(other.Select(p => p.c + p.d).Min());
        Console.WriteLine(named.Select(p => p.a).Max());
        Console.WriteLine(other.Select(p => p.c).Max());
        Console.WriteLine(plain.Where(s => s.Length > 0).Select(s => s.Length).@Min());
        Console.WriteLine(plain.@Select(s => s.Length).@Max());
        Console.WriteLine(Generic.Smallest(maybe, s => (s ?? "d").Length));
        Console.WriteLine(Generic.Smallest(plain, s => s.Length));
        Console.WriteLine(Generic.Largest(named, p => p.a));
        Console.WriteLine(Generic.Largest(other, p => p.c));
        Console.WriteLine(Generic.Largest(new Old[] { new Old(), new Old() }, o => o.Value));
        Console.WriteLine(Generic.Smallest(new List<Old> { new Old() }, o => o.Value));
        #pragma warning restore CS0618

        [Obsolete("old")]
        class Old
        {
            public int Value => 3;
        }

        static class Generic
        {
            public static int Smallest<T>(T[] items, Func<T, int> f) => items.Select(f).Min();

            public static int Smallest<T>(List<T> items, Func<T, int> f) => items.Where(x => x != null).Select(f).Min();

            public static int Largest<T>(T[] items, Func<T, int> f) => items.Select(f).Where(x => x > 0).Max();
        }
        """;

    [Theory]
    [InlineData("enable")]
    [InlineData("disable")]
    public void ElementsThatDifferOnlyInSpellingEscapedNamesAndAnObsoleteTypeCompileInOneProgram(string nullable)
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

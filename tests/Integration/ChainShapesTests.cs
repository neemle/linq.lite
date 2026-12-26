using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainShapesTests
{
    private const string Tail = """

        static class T
        {
            public static bool P(string? s) { Console.WriteLine("p" + s); return s is not null; }
            public static int L(string? s) { Console.WriteLine("l" + s); return s?.Length ?? -1; }
        }
        """;

    [Fact]
    public void StringArrayWithNullableElementsKeepsTheNullabilityOfTheCallSite()
    {
        var source = """
            using System;
            using System.Linq;

            string?[] a = { "x", null, "yyy" };
            Console.WriteLine(a.Where(s => T.P(s)).Select(s => T.L(s)).Sum());
            Console.WriteLine(a.Where(s => T.P(s)).Count());
            """ + Tail;

        var result = Parity.Intercepted(source);

        Assert.Equal(5, Parity.InterceptorCount(result));
    }

    [Fact]
    public void NullableOblivousCodeIsInterceptedWithoutWarnings()
    {
        var source = """
            #nullable disable
            using System;
            using System.Linq;

            string[] a = { "x", null, "yyy" };
            Console.WriteLine(a.Where(s => s != null).Count());
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void SelectToATupleAndANullableValueIsIntercepted()
    {
        var source = """
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            Console.WriteLine(a.Select(x => (x, name: "n" + x)).Count());
            Console.WriteLine(a.Select(x => (int?)x).Select(x => x.HasValue).Count());
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void ReferenceTypeElementsAndNestedGenericElementsAreIntercepted()
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            List<int>[] a = { new() { 1 }, new() { 1, 2 }, new() };
            Console.WriteLine(a.Where(l => l.Count > 0).Select(l => l.Count).Sum());
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void GenericMethodWithConstrainedTypeParameterIsInterceptedForWhereAndCount()
    {
        var source = """
            using System;
            using System.Linq;

            Console.WriteLine(Holder.Live(new[] { new Item(true), new Item(false), new Item(true) }));

            sealed class Item : IDisposable
            {
                public Item()
                {
                }

                public Item(bool alive)
                {
                    Alive = alive;
                }

                public bool Alive { get; }

                public void Dispose()
                {
                }
            }

            static class Holder
            {
                public static int Live<T>(T[] items) where T : class, IDisposable, new() =>
                    items.Where(i => i is Item { Alive: true }).Count();
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void GenericSelectAndSumAreIntercepted()
    {
        var source = """
            using System;
            using System.Linq;

            Console.WriteLine(Holder.Total(new[] { 1, 2, 3 }));
            Console.WriteLine(Holder.Many(new[] { 1, 2, 3 }));

            static class Holder
            {
                public static int Total<T>(T[] items) where T : struct => items.Select(i => 2).Sum();

                public static int Many<T>(T[] items) => items.Select(i => i).Count();
            }
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void ChainsOfOneShapeInTwoFilesShareOneSourceWithADeterministicHintName()
    {
        const string first =
            "using System;\nusing System.Linq;\n\nclass A { public static int Run(int[] a) => a.Where(x => x > "
                + "1).Count(); }\n";
        const string second =
            "using System;\nusing System.Linq;\n\nclass B { public static int Run(int[] a) => a.Where(x => x > "
                + "1).Count(); }\n";
        const string main =
            "using System;\n\nConsole.WriteLine(A.Run(new[] { 1, 2, 3 }) + B.Run(new[] { 1, 2, 3 }));\n";

        var one = Harness.Run([main, first, second]);
        var two = Harness.Run([main, first, second]);

        Assert.Empty(one.Diagnostics);
        var name = Assert.Single(one.GeneratedNames);
        Assert.Equal(name, Assert.Single(two.GeneratedNames));
        var shared = Assert.Single(one.GeneratedSources);
        var locations = GeneratedShapes.Locations([shared]);
        Assert.Equal(4, locations.Length);
        Assert.Equal(locations.Length, locations.Distinct().Count());
        Assert.Equal("4" + Environment.NewLine, one.Output);
    }

    [Fact]
    public void AnInaccessibleElementTypeIsIntercepted()
    {
        var source = """
            using System;
            using System.Linq;

            Console.WriteLine(Holder.Run());

            static class Holder
            {
                private sealed class Hidden(int value)
                {
                    public int Value => value;
                }

                public static int Run()
                {
                    var hidden = new[] { new Hidden(1), new Hidden(2) };
                    return hidden.Where(h => h.Value > 1).Count();
                }
            }
            """;

        Assert.Equal(2, Parity.InterceptorCount(Parity.Intercepted(source)));
    }

    [Fact]
    public void MethodGroupArgumentsAreIntercepted()
    {
        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(5),
            "Console.WriteLine(a.Where(T.P).Select(T.F).Sum());"));

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ChainInALineMappedRegionIsInterceptedAsAWhole()
    {
        var source = """
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3, 4, 5 };
            #line 500 "mapped.cs"
            Console.WriteLine(a.Where(x => x > 1)
                .Select(x => x * 2)
                .Sum());
            #line default
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("Console.WriteLine(a.Skip(1).Where<object>(o => o != null).Count());")]
    [InlineData("Console.WriteLine(a.Where(s => s != null).Take(1).Select<object, int>(o => 1).Sum());")]
    [InlineData("Console.WriteLine(a.Skip(1).Count<object>());")]
    [InlineData("Console.WriteLine(new List<string>(a).Count<object>());")]
    public void AWiderReadOverAWindowOrOfABareListIsIntercepted(string statement) =>
        Parity.Intercepted(Reading(statement));

    [Theory]
    [InlineData("Console.WriteLine(a.Append(\"z\").Where<object>(o => o != null).Count());")]
    [InlineData("Console.WriteLine(a.Skip(1).Where<object>(o => o != null).Skip(1).Count());")]
    public void AWiderReadBehindAnItemOrBeforeACountRefusesTheWholeChain(string statement) =>
        Parity.Untouched(Reading(statement));

    private static string Reading(string statement) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + "string[] a = { \"x\", \"yy\" };\n" + statement + "\n";
}

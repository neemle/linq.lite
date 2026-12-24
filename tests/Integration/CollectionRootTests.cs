using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CollectionRootTests
{
    public static TheoryData<string, int> Parts
    {
        get
        {
            var parts = new TheoryData<string, int>();
            foreach (var root in CollectionCases.All)
            {
                for (var part = 0; part < CollectionPrograms.Parts(root); part++)
                {
                    parts.Add(root.Name, part);
                }
            }

            return parts;
        }
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryLinkSequenceAnswersEveryTerminalAsSystemLinqDoes(string name, int part)
    {
        var root = CollectionCases.All.Single(candidate => candidate.Name == name);

        var sites = CollectionPrograms.Part(root, part);

        var result = Parity.Intercepted(CollectionPrograms.Source(root, sites));

        Assert.Null(result.Failure);
        Assert.Equal(
            sites.Sum(site => site.Chain.Length + (root.Opening is null ? 1 : 2)),
            Parity.InterceptorCount(result));
    }

    public static TheoryData<string> Lengthy => [.. CollectionCases.Lengthy.Select(root => root.Name)];

    [Theory]
    [MemberData(nameof(Lengthy))]
    public void AWindowInsideALongCollectionAnswersAsSystemLinqDoes(string name)
    {
        var root = CollectionCases.Lengthy.Single(candidate => candidate.Name == name);

        var sites = CollectionPrograms.Windowed(root);

        var result = Parity.Intercepted(CollectionPrograms.Source(root, sites));

        Assert.Null(result.Failure);
        Assert.NotEmpty(sites);
        Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
    }

    [Fact]
    public void AGenericCallSiteWalksTheCollectionOfItsTypeParameter()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var values in new[] { new[] { 1, 2, 3, 4 }, new int[0] })
            {
                G.Run(new HashSet<int>(values), 7);
                G.Run(new HashSet<string>(values.Select(x => x.ToString()).ToArray()), "seed");
                G.Run(new Own<int>(values), 7);
            }

            class Own<T>(IEnumerable<T> values) : HashSet<T>(values), IEnumerable<T>
            {
                IEnumerator<T> IEnumerable<T>.GetEnumerator()
                {
                    var all = new T[Count];
                    CopyTo(all);
                    try { for (var at = all.Length; at-- > 0;) yield return all[at]; }
                    finally { Console.WriteLine("disposed"); }
                }
            }

            static class G
            {
                public static void Run<E>(HashSet<E> a, E seed)
                {
                    Write(() => a.Where(x => Seen(x) != "2").Count());
                    Write(() => string.Join(",", a.Where(x => Seen(x) != "2").ToArray()));
                    Write(() => string.Join(",", a.Select(x => Seen(x)).ToList()));
                    Write(() => a.Select(x => Seen(x)).Last());
                    Write(() => a.Where(x => Seen(x) != "1").Select(x => Seen(x)).Where(x => x != "3").First());
                    Write(() => a.Select(x => new[] { x }).Aggregate(seed, (t, x) => { Seen(x[0]); return x[0]; }));
                    Write(() => a.Select(x => x).Where(x => Seen(x) != "2").Aggregate(seed, (t, x) => x, t => Seen(t)));
                    Write(() => a.Any(x => Seen(x) == "3"));
                    Write(() => a.First());
                    Write(() => a.ElementAtOrDefault(2));
                }

                private static string Seen<T>(T x)
                {
                    Console.Write(x + " ");
                    return x!.ToString()!;
                }

                private static void Write<R>(Func<R> go)
                {
                    try { Console.WriteLine(go()); }
                    catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(2 + 2 + 2 + 2 + 2 + 4 + 2 + 3 + 1 + 1 + 1, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("new HashSet<int>(v).Single()", true)]
    [InlineData("(new HashSet<int>(v)).SingleOrDefault()", true)]
    [InlineData("a.Single()", false)]
    [InlineData("a.ToList()", true)]
    [InlineData("a.Count()", true)]
    [InlineData("new Queue<int>(v).Count()", true)]
    [InlineData("new Queue<int>(v).Any()", true)]
    [InlineData("new Stack<int>(v).Count()", true)]
    [InlineData("new Stack<int>(v).Any()", true)]
    [InlineData("((IEnumerable<int>)a).Count(x => x > 1)", false)]
    public void ATerminalAloneIsInterceptedWhereTheRunTimeTypeOfTheRootAllowsIt(string call, bool intercepted)
    {
        var source = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
            + "var v = new[] { 4 };\nvar a = new HashSet<int>(v);\nConsole.WriteLine(" + call + ");\n";

        _ = intercepted ? Parity.Intercepted(source) : Parity.Untouched(source);
    }

    [Theory]
    [InlineData("Queue")]
    [InlineData("Stack")]
    public void AnInstanceMadeAtTheCallIsCopiedAndSearchedWithoutAnEnumerator(string type)
    {
        var source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var v in new[] { new[] { 1, 2, 3, 4, 5 }, new[] { 7 }, new int[0] })
            {
                var array = new {{type}}<int>(v).ToArray<int>();
                Console.WriteLine(string.Join(",", array) + ReferenceEquals(array, Array.Empty<int>()));
                Show(new {{type}}<int>(v).ToList());
                Console.WriteLine(new {{type}}<int>(v).Contains<int>(7));
                Console.WriteLine(new {{type}}<int>(v).SingleOrDefault(x => x > 6));
            }

            static void Show(List<int> list) => Console.WriteLine(string.Join(",", list) + "#" + list.Capacity);
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(4, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ADictionaryViewAtAGenericSiteIsWrittenOverItsElementAlone()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            G.Run(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 }, new() { [1] = "x", [2] = "y" });
            G.Open(new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" });

            static class G
            {
                public static void Run<T>(Dictionary<T, int> keys, Dictionary<int, T> values) where T : notnull
                {
                    Console.WriteLine(keys.Keys.Where(x => x.ToString() != "a").Count());
                    Console.WriteLine(values.Values.Select(x => x + "!").Last());
                    Console.WriteLine(keys.Keys.Any(x => x.ToString() == "b"));
                }

                public static void Open<T>(Dictionary<T, T> both) where T : notnull
                {
                    Console.WriteLine(both.Keys.Where(x => x.ToString() != "a").Count());
                    Console.WriteLine(both.Values.Where(x => x.ToString() != "1").Count());
                    Console.WriteLine(both.Where(x => x.Key.ToString() != "a").Count());
                }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(2 + 2 + 1, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AnImmutableArrayAtAGenericSiteThrowsWhereItsOwnExtensionsDo()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Immutable;
            using System.Linq;

            foreach (var values in new[] { ImmutableArray.Create("a", "b", "c"), [], default })
                G.Run(values);

            static class G
            {
                public static void Run<T>(ImmutableArray<T> a)
                {
                    Write(() => a.Where(x => x!.ToString() != "a").Count());
                    Write(() => a.Select(x => x + "!").Last());
                    Write(() => a.Where((Func<T, bool>)null!).Count());
                    Write(() => a.Count(x => x!.ToString() == "b"));
                    Write(() => a.Skip(1).Select(x => x + "!").ToArray().Length);
                }

                private static void Write<R>(Func<R> go)
                {
                    try { Console.WriteLine(go()); }
                    catch (Exception e) { Console.WriteLine(e.GetType() + (e as ArgumentException)?.ParamName); }
                }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(2 + 2 + 2 + 1 + 3, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ASegmentOfACovariantArrayIsReadAsItsElementType()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var a = new ArraySegment<object>(new string[] { "a", "b", "c", "d" }, 1, 2);
            Console.WriteLine(string.Join(",", a.Where(x => x is string).ToArray()));
            Console.WriteLine(string.Join(",", a.Select(x => x + "!").ToList()));
            Console.WriteLine(a.Skip(1).ToArray().GetType());
            Console.WriteLine(a.Count(x => x is string));
            """);

        Assert.Equal(2 + 2 + 2 + 1, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("new int[,] { { 1, 2 } }.Cast<long>().Count()")]
    [InlineData("new object[,] { { 1, 2 } }.Cast<int>().Where(x => x > 1).Count()")]
    [InlineData("new int[,] { { 1, 2 } }.Cast<int>().Select(x => x + 1).Skip(1).First()")]
    [InlineData("new int[,] { { 1, 2 } }.Cast<int>().Select(x => x + 1).Any()")]
    [InlineData("new object?[,] { { 1, null } }.OfType<int?>().Count()")]
    public void ACastThatMayThrowOrAnAnswerItsIteratorKnowsStaysOnSystemLinq(string call)
    {
        var source = "using System;\nusing System.Linq;\n"
            + "try { Console.WriteLine(" + call + "); }\n"
            + "catch (InvalidCastException e) { Console.WriteLine(e.GetType()); }\n";

        Parity.Untouched(source);
    }

    // The runtime casts a grid of uint or of an enum to int[,]: each cell then converts as its own type does.
    [Fact]
    public void AGridOfAnotherElementTypeThanTheCastSaysIsReadAsSystemLinqReadsIt()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var unsigned = (int[,])(object)new uint[,] { { 1, 2 }, { 3, uint.MaxValue } };
            var days = (int[,])(object)new DayOfWeek[,] { { DayOfWeek.Monday, DayOfWeek.Friday } };
            var none = (int[,])(object)new uint[0, 2];
            var own = new[,] { { 4, 5 } };

            foreach (var cells in new[] { unsigned, days, none, own })
            {
                T.Write(() => cells.Cast<int>().Sum());
                T.Write(() => cells.Cast<int>().Count());
                T.Write(() => cells.Cast<int>().Where(x => x > 1).Select(x => x + 1).Sum());
                T.Write(() => cells.Cast<int>().First());
                T.Write(() => cells.OfType<int>().Count());
                T.Write(() => string.Join(",", cells.OfType<int>().ToArray()));
                T.Write(() => string.Join(",", cells.OfType<int>().Where(x => x > 1).ToList()));
                T.Write(() => cells.Cast<object>().Select(x => x.GetType().Name).Last());
                G.Run(cells);
            }

            static class G
            {
                public static void Run<TCell>(TCell[,] cells) =>
                    T.Write(() => cells.Cast<TCell>().Where(x => x!.ToString() != "1").Count());
            }

            static class T
            {
                public static void Write<R>(Func<R> go)
                {
                    try { Console.WriteLine(go()); }
                    catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Contains("InvalidCastException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AGridHandedBackBeforeADroppedSkipSplitsOrARangeIsTakenIsNamedByWhatHoldsIt()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var own = new[,] { { 1, 2, 3 }, { 4, 5, 6 } };
            var unsigned = (int[,])(object)new uint[,] { { 1, 2, 3 } };
            foreach (var cells in new[] { own, unsigned })
            {
                T.Write(() => cells.Cast<int>().Where(x => x > 1).Skip(1).Count());
                T.Write(() => cells.OfType<int>().Where(x => x > 1).Skip(0).First());
                T.Write(() => cells.Cast<int>().Where(x => x > 1).Select(x => x + 1).Skip(1).Sum());
                T.Write(() => cells.Cast<int>().Where(x => x > 1).Skip(1).Take(2).ToList().Count);
                T.Write(() => cells.Cast<int>().Take(1..).Sum());
            }

            var cube = new[,,] { { { 1, 2 }, { 3, 4 } } };
            T.Write(() => cube.Cast<int>().Where(x => x > 1).Skip(1).Last());
            var days = new[,] { { DayOfWeek.Monday, DayOfWeek.Friday } };
            T.Write(() => days.Cast<DayOfWeek>().Where(x => x > 0).Skip(1).Single());

            static class T
            {
                public static void Write<R>(Func<R> go)
                {
                    try { Console.WriteLine(go()); }
                    catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Contains("InvalidCastException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AGridOfMoreCellsThanAnIntCountsAnswersWhatSystemLinqAnswers()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var cells = new byte[50000, 50000];
            T.Write(() => cells.Cast<byte>().First());
            T.Write(() => cells.Cast<byte>().ElementAt(5));
            T.Write(() => cells.Cast<byte>().Contains((byte)0));
            T.Write(() => cells.Cast<byte>().Any(x => x == 0));
            T.Write(() => cells.Cast<byte>().Where(x => x == 0).First());
            T.Write(() => cells.Cast<byte>().Where(x => x == 0).Skip(1).First());
            T.Write(() => cells.Cast<byte>().Select(x => x + 1).First());
            T.Write(() => cells.Cast<byte>().Single());
            T.Write(() => cells.OfType<byte>().Any());
            T.Write(() => cells.Cast<byte>().Count());
            T.Write(() => cells.Cast<byte>().Any());
            T.Write(() => cells.Cast<byte>().ToArray().Length);
            T.Write(() => cells.Cast<byte>().ToList().Count);

            static class T
            {
                public static void Write<R>(Func<R> go)
                {
                    try { Console.WriteLine(go()); }
                    catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Contains("OverflowException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AMappedGridIsBuiltOnceWithTheSelectorRunForEachCellInOrder()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var full = new[,] { { 1, 2 }, { 3, 4 } };
            var none = new int[0, 2];
            var seen = new List<object>();

            foreach (var cells in new[] { full, none })
            {
                var array = cells.Cast<object>().Select(x => { seen.Add(x); return (int)x + 1; }).ToArray();
                var list = cells.Cast<object>().Select(x => x).Select(x => x.ToString()).ToList();
                Console.WriteLine(string.Join(",", array) + "#" + (array.Length == 0 && array == Array.Empty<int>()));
                Console.WriteLine(string.Join(",", list) + "#" + list.Capacity);
            }

            try
            {
                full.Cast<int>().Select(x => { seen.Add(x); return 1 / (x - 3); }).ToArray();
            }
            catch (DivideByZeroException)
            {
                Console.WriteLine(string.Join(",", seen));
            }
            """);

        Assert.Null(result.Failure);
        Assert.Contains("2,3,4,5#False", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void APositionInAGridBehindCastIsAnsweredAsSystemLinqAnswersIt()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var full = new[,] { { 1, 2 }, { 3, 4 } };
            var none = new int[0, 2];

            foreach (var cells in new[] { full, none })
            {
                foreach (var n in new[] { -1, 0, 1, 2, 4, 5 })
                {
                    T.Write(() => cells.Cast<object>().Take(n).Last());
                    T.Write(() => cells.Cast<object>().Take(n).LastOrDefault());
                    T.Write(() => cells.Cast<object>().Skip(n).First());
                    T.Write(() => cells.Cast<object>().Skip(n).FirstOrDefault());
                    T.Write(() => cells.Cast<object>().Skip(1).Take(n).Last());
                    T.Write(() => cells.Cast<object>().ElementAt(n));
                    T.Write(() => cells.Cast<object>().ElementAtOrDefault(n));
                    T.Write(() => cells.Cast<object>().Skip(1).ElementAt(n));
                    T.Write(() => cells.Cast<object>()
                        .Select(x => { Console.Write("s" + x); return x; }).Take(n).Last());
                }

                T.Write(() => cells.Cast<object>().First());
                T.Write(() => cells.Cast<object>().Last());
                T.Write(() => cells.Cast<object>().ElementAt(^1));
            }

            static class T
            {
                public static void Write<R>(Func<R> go)
                {
                    try { Console.WriteLine(go()); }
                    catch (ArgumentException e) { Console.WriteLine(e.GetType().Name + e.ParamName); }
                    catch (Exception e) { Console.WriteLine(e.GetType().Name); }
                }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Contains("ArgumentOutOfRangeExceptionindex", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AGridOfCellsThatAreNotSharedIsAlsoAskedForItsLength()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var cells = new string[,] { { "a", "b" }, { "c", "d" } };
            Console.WriteLine(cells.Cast<string>().First());
            Console.WriteLine(cells.OfType<string>().Where(x => x != "a").Count());
            """);

        Assert.Contains(result.GeneratedSources, text => text.Contains(".LongLength > ", StringComparison.Ordinal));
    }

    [Fact]
    public void TheCastBeforeAChainIsNoReportEntryOfItsOwn()
    {
        var chains = ReportReader.Chains(Harness.Report("""
            using System;
            using System.Linq;

            var a = new string[,] { { "a", "b" }, { "c", "d" } };
            Console.WriteLine(a.Cast<object>().Where(x => x is string).Count());
            Console.WriteLine(a.OfType<string>().Last());
            """).Report);

        Assert.Equal(["Where.Count", "Last"], chains.Select(chain => chain.Chain));
        Assert.All(chains, chain => Assert.Equal("Intercepted", chain.Outcome));
    }

    [Theory]
    [InlineData("IEnumerable<int> a = new[] { 1, 2, 3 };", "RootTypeNotSupported")]
    [InlineData("IList<int> a = new[] { 1, 2, 3 };", "RootTypeNotSupported")]
    [InlineData("var a = new Two();", "RootTypeNotSupported")]
    public void AnInterfaceOrATypeOfTwoSequencesStaysOnSystemLinq(string root, string reason)
    {
        var source = "using System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
            + "using System.Linq;\n" + root + "\nConsole.WriteLine(a.Where((int x) => x > 1).Count());\n"
            + "class Two : IEnumerable<string>, IEnumerable<int>\n{\n    "
            + "IEnumerator<int> IEnumerable<int>.GetEnumerator() => "
            + "((IEnumerable<int>)new[] { 1, 2 }).GetEnumerator();\n"
            + "    public IEnumerator<string> GetEnumerator() => throw new NotSupportedException();\n"
            + "    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();\n}\n";

        Parity.Untouched(source);
        Assert.Equal(reason, Assert.Single(ReportReader.Chains(Harness.Report(source).Report)).Reason);
    }

    [Fact]
    public void AHashSetOfTheConsumersOwnIsReadAsTheTypeItIs()
    {
        const string source = """
            using System;
            using System.Linq;
            using Own;

            Console.WriteLine(new HashSet<int> { 1, 2 }.Count(x => x > 1));

            namespace Own
            {
                class HashSet<T> : System.Collections.Generic.List<T>;
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.DoesNotContain(result.GeneratedSources, text => text.Contains("HashSet", StringComparison.Ordinal));
    }
}

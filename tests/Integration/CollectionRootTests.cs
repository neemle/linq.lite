using System.Runtime.InteropServices;
using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CollectionRootTests
{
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

    [Fact]
    public void ASelectBehindAnInterfaceIsSortedByTheRunTimeTypeAsSystemLinqSortsIt()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            IList<int>[] lists =
            [
                new[] { 1, 2, 3 }, Array.Empty<int>(), new List<int> { 1, 2, 3 }, new Own { 1, 2 },
                new List<int>().AsReadOnly(), new Seen(),
            ];
            ICollection<int>[] held = [new[] { 1, 2 }, new HashSet<int> { 3, 1 }, new Seen(), new HashSet<int>()];
            IReadOnlyCollection<int>[] read =
            [
                new[] { 2, 1 }, new Queue<int>([5, 6]), new Seen(),
                Enumerable.Range(0, 3) as IReadOnlyCollection<int> ?? new[] { 0 },
            ];
            foreach (var values in lists)
            {
                Write(() => string.Join(",", values.Select(x => Shown(x)).ToArray()));
                Write(() => values.Select(x => Shown(x)).Where(x => x > 1).ToList().Count);
                Write(() => values.Select(x => Shown(x)).Count());
                Write(() => values.Select(x => Shown(x)).First());
                Write(() => values.Select(x => Shown(x)).ElementAt(1));
                Write(() => values.Select(x => Shown(x)).Sum());
                IEnumerable<int> passed = values.Select(x => x + 1);
                Write(() => passed.Last());
            }

            foreach (var values in held)
            {
                Write(() => values.Select(x => Shown(x)).Count());
                Write(() => values.Select(x => Shown(x)).Select(x => x * 2).LastOrDefault());
                Write(() => values.Select(x => Shown(x)).Single());
            }

            foreach (var values in read)
            {
                Write(() => values.Select(x => Shown(x)).Contains(2));
                Write(() => values.Select(x => Shown(x)).Aggregate((a, b) => a + b));
                Write(() => string.Join(",", values.Select(x => Shown(x)).Where(x => x > 0).ToArray()));
            }

            IList<object> wider = new[] { "a" };
            Write(() => wider.Select(x => x).ToList().Count);
            IList<int> none = null!;
            Write(() => none.Select(x => x).Count());

            static int Shown(int x)
            {
                Console.Write(x + " ");
                return x;
            }

            static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name); }
            }

            class Own : List<int>;

            sealed class Seen : IList<int>, IReadOnlyCollection<int>
            {
                public int Count { get { Console.Write("count "); return 2; } }
                public bool IsReadOnly => true;
                public int this[int index]
                {
                    get { Console.Write("at" + index + " "); return index + 1; }
                    set => throw new NotSupportedException();
                }

                public IEnumerator<int> GetEnumerator()
                {
                    Console.Write("open ");
                    yield return 1;
                    yield return 2;
                }

                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
                public void Add(int item) => throw new NotSupportedException();
                public void Clear() => throw new NotSupportedException();
                public bool Contains(int item) => throw new NotSupportedException();
                public void CopyTo(int[] array, int arrayIndex) => throw new NotSupportedException();
                public int IndexOf(int item) => throw new NotSupportedException();
                public void Insert(int index, int item) => throw new NotSupportedException();
                public bool Remove(int item) => throw new NotSupportedException();
                public void RemoveAt(int index) => throw new NotSupportedException();
            }
            """, left: ["Last RootTypeNotSupported"]);

        Assert.Null(result.Failure);
    }

    [Theory]
    [InlineData("new HashSet<int>(v).Single()", true)]
    [InlineData("(new HashSet<int>(v)).SingleOrDefault()", true)]
    [InlineData("a.Single()", true)]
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
    [InlineData("var a = new HashSet<int> { 4 };", true)]
    [InlineData("HashSet<int> a = new() { 4 };", true)]
    [InlineData("var a = new HashSet<int> { 4 }; a.Remove(3); Console.WriteLine(a.Count);", true)]
    [InlineData("var a = new HashSet<int> { 4 }; a = new Own();", false)]
    [InlineData("var a = new HashSet<int> { 4 }; void Set() => a = new Own(); Set();", false)]
    [InlineData("var a = new HashSet<int> { 4 }; H.Give(out a);", false)]
    [InlineData("var a = new HashSet<int> { 4 }; H.Give(out a!);", false)]
    [InlineData("var a = new HashSet<int> { 4 }; (a, var b) = (new Own(), 1);", false)]
    [InlineData("var a = new HashSet<int> { 4 }; ref var r = ref a; r = new Own();", false)]
    [InlineData("HashSet<int> a = new Own();", false)]
    [InlineData("var a = H.Shared;", false)]
    public void ALocalOrAPrivateReadonlyFieldThatIsNeverStoredIntoIsItsStaticType(string held, bool intercepted)
    {
        var root = held == "var a = H.Shared;" ? "H.Shared" : "a";
        var source = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
            + held + "\nConsole.WriteLine(H.Single() + " + root + ".SingleOrDefault());\n"
            + "class Own : HashSet<int>;\n"
            + "static class H\n{\n    private static readonly HashSet<int> kept = new() { 4 };\n"
            + "    public static readonly HashSet<int> Shared = new() { 4 };\n"
            + "    public static int Single() => kept.Single();\n"
            + "    public static void Give(out HashSet<int> a) => a = new Own();\n}\n";

        var result = Parity.Intercepted(source, left: intercepted ? [] : ["SingleOrDefault LinkOutsideUnitTable"]);

        Assert.Null(result.Failure);
        Assert.Equal(intercepted ? 2 : 1, Parity.InterceptorCount(result));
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
            """, left: ["Where.Count RootTypeNotSupported"]);

        Assert.Null(result.Failure);
        Assert.Equal(2 + 2 + 1 + 2 + 2, Parity.InterceptorCount(result));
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
    public void ADictionaryViewBesideATypeTheGeneratedFileCannotNameIsLeftToSystemLinq()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Console.WriteLine(new Graph<string>().Count("a"));
            Console.WriteLine(Cache.Count("a"));
            Console.WriteLine(Cache.Closed());
            Console.WriteLine(Shared.Count("a"));

            class Graph<T> where T : notnull
            {
                private class Node;
                public class Leaf;

                private readonly Dictionary<T, Node> nodes = new();
                private readonly Dictionary<Node, T> names = new();
                private readonly Dictionary<T, Leaf> leaves = new();

                public int Count(T key)
                {
                    nodes[key] = new Node();
                    names[new Node()] = key;
                    leaves[key] = new Leaf();
                    return nodes.Keys.Where(_ => true).Count()
                        + names.Values.Where(_ => true).Count()
                        + leaves.Keys.Where(_ => true).Count();
                }
            }

            static class Cache
            {
                private sealed class Entry;

                public static int Count<T>(T key) where T : notnull
                {
                    var entries = new Dictionary<T, Entry> { [key] = new Entry() };
                    var lists = new Dictionary<T, List<Entry>> { [key] = new() };
                    var pairs = new Dictionary<T, (T, Entry[])> { [key] = (key, []) };
                    return entries.Keys.Where(_ => true).Count()
                        + lists.Keys.Where(_ => true).Count()
                        + pairs.Keys.Where(_ => true).Count();
                }

                public static int Closed()
                {
                    var entries = new Dictionary<int, Entry> { [1] = new Entry() };
                    var entered = new Dictionary<Entry, int> { [new Entry()] = 1 };
                    return entries.Keys.Where(_ => true).Count() + entered.Values.Where(_ => true).Count();
                }
            }

            static class Shared
            {
                public static int Count<T>(T key) where T : notnull
                {
                    var lists = new Dictionary<T, List<T>> { [key] = [key] };
                    return lists.Keys.Where(_ => true).Count();
                }
            }
            """, left: [.. Enumerable.Repeat("Where.Count RootTypeNotSupported", 7)]);

        Assert.Null(result.Failure);
        Assert.Equal(2 + 2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AGivenDefaultOverConcatOnACollectionIsTheAnswerWhereBothSourcesAreEmpty()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var v in new[] { new int[0], new[] { 4 } })
            {
                var set = new HashSet<int>(v);
                var queue = new Queue<int>(v);
                var none = new List<int>();
                var one = new List<int> { 6 };
                int[] bare = { };
                Console.WriteLine(set.Concat(none).FirstOrDefault(17));
                Console.WriteLine(set.Concat(none).LastOrDefault(23));
                Console.WriteLine(set.Concat(one).FirstOrDefault(17));
                Console.WriteLine(set.Concat(one).LastOrDefault(23));
                Console.WriteLine(queue.Concat(bare).FirstOrDefault(29));
                Console.WriteLine(queue.Concat(bare).LastOrDefault(31));
                Console.WriteLine(queue.Concat(set).FirstOrDefault(37));
                Console.WriteLine(queue.Concat(set).LastOrDefault(41));
            }

            var names = new HashSet<string>();
            Console.WriteLine(names.Concat(new List<string>()).FirstOrDefault("given"));
            Console.WriteLine(names.Concat(new string[0]).LastOrDefault("kept"));
            """);

        Assert.Null(result.Failure);
        Assert.Equal((8 + 2) * 2, Parity.InterceptorCount(result));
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
    [InlineData("new int[,] { { 1, 2 } }.Cast<long>().Select(x => x + 1).ElementAt(0)")]
    [InlineData("new int[,] { { 1, 2 } }.Cast<int>().Select(x => x + 1).Skip(1).First()")]
    [InlineData("new int[,] { { 1, 2 } }.Cast<int>().Select(x => x + 1).Any()")]
    [InlineData("new int[,] { { 1, 2 } }.OfType<long>().Count()")]
    [InlineData("new object[,] { { \"a\", 1 } }.Cast<int>().Skip(1).First()")]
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
            """, left: ["Where.Count RootTypeNotSupported"]);

        Assert.Null(result.Failure);
        Assert.Contains("InvalidCastException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ACastThatMayThrowConvertsEachCellAsTheWalkReachesIt()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var mixed = new object?[,] { { "x", 1 }, { null, 2 } };
            var longs = new long?[,] { { 1, null } };
            var ints = new int[,] { { 1, 2 } };
            Write(() => mixed.Cast<int>().Count());
            Write(() => mixed.Cast<int>().LongCount());
            Write(() => mixed.Cast<int>().ElementAt(1));
            Write(() => mixed.Cast<int>().First());
            Write(() => mixed.Cast<string>().Where(x => x is not null).Count());
            Write(() => longs.Cast<long>().First());
            Write(() => longs.Cast<long>().Sum(x => 1));
            Write(() => ints.Cast<long>().ToList().Count);
            Write(() => ints.OfType<int?>().Count(x => x > 1));
            Write(() => mixed.OfType<int?>().Count());
            Write(() => mixed.OfType<string?>().Last());
            Write(() => longs.OfType<long>().ToArray().Length);
            Write(() => longs.OfType<long?>().ToList().Count);

            static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name); }
            }
            """);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void AnArrayOfAnotherElementTypeInAnArrayVariableIsAnsweredAsItsBoxesConvert()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            foreach (var a in new[] { new int[,] { { 1, 2 }, { 3, 4 } }, (int[,])(object)new uint[,] { { 1, 2 } } })
            {
                Write(() => a.Cast<int>().Count(x => x > 1));
                Write(() => string.Join(",", a.Cast<int>().Where(x => x > 1).Select(x => x + 1).ToArray()));
                Write(() => a.OfType<int>().Sum());
                Write(() => a.OfType<int>().Where(x => x > 1).Count());
                Write(() => a.Cast<int>().Skip(1).Take(2).Sum());
            }

            static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name); }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(2 + 4 + 2 + 3 + 4, Parity.InterceptorCount(result));
    }

    [Fact]
    public void TheSmallestAndTheGreatestCharOfAStringAreFoundByItsCodeUnits()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            foreach (var text in new[] { "hello", "a", "\uffff\u0001Z", "", null })
            {
                Write(() => text!.Min());
                Write(() => text!.Max());
            }

            static void Write(Func<char> go)
            {
                try { Console.WriteLine((int)go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + (e as ArgumentException)?.ParamName); }
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AStringAtAGenericSiteHandsItsCharsOnAsTheMethodsOwnTypeParameter()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            foreach (var text in new[] { "abcde", "" })
            {
                G.Run(text, c => c + "!");
                G.Run(text, c => (int)c);
                G.Run(text, c => (c, c));
                Console.WriteLine(G.Fold(text, "", (sum, c) => sum + c));
            }

            static class G
            {
                public static void Run<T>(string text, Func<char, T> map)
                {
                    Console.WriteLine(string.Join(",", text.Where(c => c > 'a').Select(map).ToArray()));
                    Console.WriteLine(text.Select(map).Count(x => x!.GetHashCode() != 0));
                    Console.WriteLine(text.Select(map).FirstOrDefault());
                }

                public static TSum Fold<TSum>(string text, TSum seed, Func<TSum, char, TSum> add) =>
                    text.Select(c => c).Aggregate(seed, add);
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(3 + 2 + 2 + 2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ANullableValueIsSoughtInAWrappedRootWithoutADiagnostic()
    {
        var result = Parity.Intercepted("""
            #nullable enable
            using System;
            using System.Linq;

            string[] a = ["a", "b"];
            string? sought = args.Length > 0 ? args[0] : null;
            Console.WriteLine(a.Append("x").Contains(sought));
            Console.WriteLine(a.Concat(new[] { "c" }).Contains(sought));
            """);

        Assert.Null(result.Failure);
        Assert.Equal(2 + 2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ATypeOfTwoSequencesIsWalkedAsTheOneTheCallBinds()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            var a = new Two();
            Console.WriteLine(a.Count<int>(x => x > 1));
            Console.WriteLine(string.Join(",", a.Where((string x) => x != "b").ToArray()));
            Console.WriteLine(a.Select((int x) => x + 1).Last());
            var l = new Both { 7, 8 };
            Console.WriteLine(l.Where((string x) => x.Length > 0).Count());
            Console.WriteLine(l.Where((int x) => x > 7).Count());

            class Two : IEnumerable<string>, IEnumerable<int>
            {
                IEnumerator<int> IEnumerable<int>.GetEnumerator() => ((IEnumerable<int>)new[] { 1, 2 }).GetEnumerator();
                public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)["a", "b"]).GetEnumerator();
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }

            class Both : List<int>, IEnumerable<string>
            {
                IEnumerator<string> IEnumerable<string>.GetEnumerator() => ((IEnumerable<string>)["x"]).GetEnumerator();
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(1 + 2 + 2 + 2 + 2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ACollectionInterfaceIsAskedWhatSystemLinqAsksOfAnyObjectBehindIt()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            IList<int> a = new Logged();
            ICollection<int> c = new Logged();
            IReadOnlyList<int> r = new Logged();
            IList<int> one = new[] { 7 };
            Console.WriteLine(a.Count());
            Console.WriteLine(a.Any());
            Console.WriteLine(a.ElementAt(1));
            Console.WriteLine(a.ElementAtOrDefault(9));
            Console.WriteLine(one.Single());
            Console.WriteLine(c.Count());
            Console.WriteLine(a.Append(4).Count());
            Console.WriteLine(string.Join(",", r.Prepend(0).ToList()));
            Console.WriteLine(r.Concat(new[] { 5 }).ToArray().Length);
            Console.WriteLine(c.Concat(a).Sum());

            class Logged : IList<int>, IReadOnlyList<int>
            {
                private readonly List<int> list = [1, 2, 3];
                public int Count { get { Console.WriteLine("count"); return list.Count; } }
                public bool IsReadOnly => false;
                public int this[int index]
                {
                    get { Console.WriteLine("at " + index); return list[index]; }
                    set => list[index] = value;
                }
                public IEnumerator<int> GetEnumerator() { Console.WriteLine("walk"); return list.GetEnumerator(); }
                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
                public void CopyTo(int[] array, int index) { Console.WriteLine("copy"); list.CopyTo(array, index); }
                public bool Contains(int item) => list.Contains(item);
                public void Add(int item) => list.Add(item);
                public void Clear() => list.Clear();
                public bool Remove(int item) => list.Remove(item);
                public int IndexOf(int item) => list.IndexOf(item);
                public void Insert(int index, int item) => list.Insert(index, item);
                public void RemoveAt(int index) => list.RemoveAt(index);
            }
            """);

        Assert.Null(result.Failure);
        Assert.Equal(6 + (4 * 2), Parity.InterceptorCount(result));
    }

    [Fact]
    public void ASkipOfNothingAfterAnIndexLinkStillGrowsItsOwnList()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var a = new[] { 1, 2, 3, 4, 5, 6 };
            var kept = a.Where((x, i) => i > 0).Skip(0).ToList();
            Console.WriteLine(kept.Count + " " + kept.Capacity);
            var mapped = new List<int>(a).Select((x, i) => x + i).Skip(-1).ToList();
            Console.WriteLine(mapped.Count + " " + mapped.Capacity);
            """);

        Assert.Null(result.Failure);
        Assert.Equal(3 + 3, Parity.InterceptorCount(result));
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
            """, left: ["Take.Sum LinkOutsideUnitTable"]);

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
            Console.WriteLine("grid of " + cells.LongLength + " cells");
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
        Assert.Contains("grid of 2500000000 cells", result.Output, StringComparison.Ordinal);
        // The record of where the 2.5 GB grid was walked.
        TestContext.Current.TestOutputHelper?.WriteLine("ran on " + RuntimeInformation.OSDescription + " "
            + RuntimeInformation.ProcessArchitecture + ", " + RuntimeInformation.FrameworkDescription + ", "
            + GC.GetGCMemoryInfo().TotalAvailableMemoryBytes + " bytes available" + Environment.NewLine
            + result.Output);
    }

    public static TheoryData<TerminalKind> Terminals => [.. TerminalForms.Tabled];

    // A Skip behind a Where splits the walk of a grid of an enum too, for every terminal of the table.
    [Theory]
    [MemberData(nameof(Terminals))]
    public void AnEnumGridWithASkipBehindAWhereAnswersEveryTerminalAsSystemLinq(TerminalKind terminal)
    {
        string[] chains =
        [
            ".Where(x => T.P(x)).Skip(1)", ".Where(x => T.P(x)).Select(x => T.S(x)).Skip(1)",
            ".Select(x => T.S(x)).Where(x => T.P(x)).Skip(1)", ".Where(x => T.P(x)).Skip(1).Take(2)",
        ];
        string[] roots =
        [
            "plane.Cast<DayOfWeek>()", "plane.OfType<DayOfWeek>()", "cube.Cast<DayOfWeek>()",
            "cube.OfType<DayOfWeek>()",
        ];
        // The int terminals take the number of the day.
        var number = terminal is TerminalKind.Sum or TerminalKind.Min or TerminalKind.Max
            ? ".Select(x => (int)x)"
            : "";
        var call = "." + TerminalForms.Method(terminal) + "(" + Argument(terminal) + ")";
        var sites = (from root in roots from chain in chains select root + chain + number + call).ToArray();
        var source = """
            using System;
            using System.Linq;

            var plane = new[,] { { DayOfWeek.Monday, DayOfWeek.Sunday, DayOfWeek.Friday },
                { DayOfWeek.Tuesday, DayOfWeek.Monday, DayOfWeek.Saturday } };
            var cube = new[,,] { { { DayOfWeek.Friday, DayOfWeek.Monday }, { DayOfWeek.Friday, DayOfWeek.Sunday } } };

            """ + string.Join('\n', sites.Select((site, at) => "T.Write(\"" + at + "\", () => " + site + ");")) + """


            static class T
            {
                public static bool P(DayOfWeek x) { Console.Write("p" + (int)x + " "); return x != DayOfWeek.Sunday; }

                public static DayOfWeek S(DayOfWeek x) { Console.Write("s" + (int)x + " "); return x; }

                public static void Write<R>(string name, Func<R> go)
                {
                    try
                    {
                        object? value = go();
                        Console.WriteLine(name + " = " + (value is System.Collections.IEnumerable all
                            ? string.Join(",", all.Cast<object>()) : value));
                    }
                    catch (Exception e) { Console.WriteLine(name + " ! " + e.GetType().Name); }
                }
            }
            """;
        var run = Harness.Report(source);

        var result = Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        var entries = ReportReader.Chains(run.Report)
            .Where(entry => entry.Chain.Contains("Where", StringComparison.Ordinal))
            .ToArray();
        var left = entries.Where(entry => entry.Outcome != "Intercepted")
            .Select(entry => entry.Chain + " " + entry.Reason + " " + entry.Link);
        Assert.True(!left.Any(), string.Join('\n', left.Distinct()));
        Assert.Equal(sites.Length, entries.Length);
        Assert.Null(result.Failure);
    }

    private static string Argument(TerminalKind terminal) => TerminalForms.Argument(terminal) switch
    {
        TerminalArgumentForm.None => "",
        TerminalArgumentForm.Index => "1",
        TerminalArgumentForm.Value => "DayOfWeek.Friday",
        TerminalArgumentForm.Second => "new[] { DayOfWeek.Monday }",
        TerminalArgumentForm.Fold => "(t, x) => x",
        TerminalArgumentForm.SeededFold => "7, (t, x) => t * 10 + (int)x",
        TerminalArgumentForm.SelectedFold => "7, (t, x) => t * 10 + (int)x, t => t + 1",
        TerminalArgumentForm.KeySelector => "x => x",
        TerminalArgumentForm.ElementSelectors => "x => x, x => (int)x",
        _ => "x => x > DayOfWeek.Monday",
    };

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
            """, left: ["ElementAt LinkOutsideUnitTable", "Select.Take.Last LinkOutsideUnitTable"]);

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
    public void ACountBehindSelectsOverAClassThatSaysNoCountIsCountedByTheWalk() => Parity.Intercepted("""
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(new Bag().Select(x => { Console.Write(x); return x; }).Count());
        Console.WriteLine(new Bag().Select(x => x + "!").Select(x => { Console.Write(x); return x; }).Count());

        sealed class Bag : IEnumerable<string>
        {
            public IEnumerator<string> GetEnumerator()
            {
                yield return "a";
                yield return "b";
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        """);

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

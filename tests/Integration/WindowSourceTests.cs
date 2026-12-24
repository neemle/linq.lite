using Xunit;

namespace LinqLite.Integration.Tests;

// A source that is not exactly T[] or List<T> behind that static type: the reference's window reads it through
// IList<T> and copies and searches it element by element.
public sealed class WindowSourceTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        object[] covariant = new string[] { "a", "b", "c", "d" };
        int[] unsigned = (int[])(object)new uint[] { 1, uint.MaxValue, 3, 4 };
        List<int> derived = new Derived { 1, 2, 3, 4 };
        List<int> own = new Own { 1, 2, 3, 4 };

        foreach (var count in new[] { -1, 0, 1, 3, 9 })
        {
            T.Write(() => covariant.Skip(count).ToArray().GetType().Name);
            T.Write(() => string.Join(",", covariant.Skip(count).ToArray()));
            T.Write(() => string.Join(",", covariant.Take(count).ToList()));
            T.Write(() => covariant.Skip(count).Contains("c"));
            T.Write(() => covariant.Skip(count).Last(x => ((string)x).Length > 0));
            T.Write(() => string.Join(",", unsigned.Skip(count).ToArray()));
            T.Write(() => unsigned.Skip(count).Contains(-1));
            T.Write(() => unsigned.Skip(count).Sum());
            T.Write(() => string.Join(",", derived.Skip(count).ToList()));
            T.Write(() => derived.Skip(count).Contains(3));
            T.Write(() => string.Join(",", own.Skip(count).ToArray()));
            T.Write(() => string.Join(",", own.Take(count).ToList()));
            T.Write(() => own.Skip(count).Contains(30));
            T.Write(() => own.Skip(count).Count());
            T.Write(() => own.Skip(count).Any());
            T.Write(() => own.Skip(count).First());
            T.Write(() => own.Skip(count).Last());
            T.Write(() => own.Skip(count).Sum());
            T.Write(() => own.Skip(count).ElementAt(1));
            T.Write(() => own.Skip(count).Last(x => x > 0));
        }

        class Derived : List<int>
        {
        }

        // Reads through IList<T> see ten times each element and one element less.
        class Own : List<int>, IList<int>
        {
            int ICollection<int>.Count => base.Count - 1;

            int IList<int>.this[int index]
            {
                get => base[index] * 10;
                set => throw new NotSupportedException();
            }
        }

        static class T
        {
            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }
        """;

    // Every Count and indexer read through IList<T> is written, and the Count of Falling is 0 after its first answer.
    private const string Calls = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;

        foreach (var count in new[] { -1, 0, 1, 3, 9 })
        {
            foreach (var take in new[] { 1, 2, 9 })
            {
                Both(() => new Traced { 1, 2, 3, 4 }, count, take);
                Both(() => new Falling { 1, 2, 3, 4 }, count, take);
            }
        }

        static void Both(Func<List<int>> make, int skip, int take)
        {
            T.Write(() => make().Skip(skip).Take(take).Count());
            T.Write(() => make().Skip(skip).Take(take).Any());
            T.Write(() => make().Skip(skip).Take(take).First());
            T.Write(() => make().Skip(skip).Take(take).FirstOrDefault());
            T.Write(() => make().Skip(skip).Take(take).Last());
            T.Write(() => make().Skip(skip).Take(take).LastOrDefault());
            T.Write(() => make().Skip(skip).Take(take).Single());
            T.Write(() => make().Skip(skip).Take(take).SingleOrDefault());
            T.Write(() => make().Skip(skip).Take(take).ElementAt(0));
            T.Write(() => make().Skip(skip).Take(take).ElementAt(1));
            T.Write(() => make().Skip(skip).Take(take).ElementAt(-1));
            T.Write(() => make().Skip(skip).Take(take).ElementAtOrDefault(0));
            T.Write(() => make().Skip(skip).Take(take).ElementAtOrDefault(1));
            T.Write(() => make().Skip(skip).Take(take).ElementAtOrDefault(4));
            T.Write(() => make().Skip(skip).Take(take).Contains(2));
            T.Write(() => string.Join(",", make().Skip(skip).Take(take).ToArray()));
            T.Write(() => string.Join(",", make().Skip(skip).Take(take).ToList()));
            T.Write(() => make().Skip(skip).Take(take).Sum());
            T.Write(() => make().Skip(skip).Take(take).Last(x => x > 0));
        }

        class Traced : List<int>, IList<int>
        {
            int ICollection<int>.Count => Answer();

            int IList<int>.this[int index]
            {
                get
                {
                    T.Trace.Append(" i").Append(index);
                    return base[index];
                }

                set => throw new NotSupportedException();
            }

            protected virtual int Answer()
            {
                T.Trace.Append(" C");
                return base.Count;
            }
        }

        class Falling : Traced
        {
            private bool answered;

            protected override int Answer()
            {
                var held = base.Answer();
                var first = !answered;
                answered = true;
                return first ? held : 0;
            }
        }

        static class T
        {
            public static readonly StringBuilder Trace = new();

            public static void Write<R>(Func<R> go)
            {
                Trace.Clear();
                string outcome;
                try { outcome = "= " + go(); }
                catch (Exception e) { outcome = "! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(outcome + Trace);
            }
        }
        """;

    [Fact]
    public void ACovariantArrayAndASubclassOfListGiveWhatSystemLinqGives() => Parity.Intercepted(Program);

    [Fact]
    public void ASubclassOfListThatReimplementsIListSeesTheCallsOfSystemLinq() => Parity.Intercepted(Calls);
}

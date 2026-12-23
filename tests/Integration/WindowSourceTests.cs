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

    [Fact]
    public void ACovariantArrayAndASubclassOfListGiveWhatSystemLinqGives() => Parity.Intercepted(Program);
}

using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReducingTerminalTests
{
    [Theory]
    [MemberData(nameof(ReducingTerminalPrograms.Names), MemberType = typeof(ReducingTerminalPrograms))]
    public void ReducingTerminalBehindAChainAnswersAndCallsAsSystemLinq(string family)
    {
        var source = ReducingTerminalPrograms.Source(family);

        Parity.Intercepted(source);

        var chains = ReportReader.Chains(Harness.Report(source).Report);
        Assert.All(chains, chain => Assert.Equal(ReportDescriptors.InterceptedId, chain.Id));
    }

    [Fact]
    public void ReducingTerminalOverACollectionAnswersAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Collections.ObjectModel;
            using System.Linq;

            var set = new HashSet<int> { 3, 1, 2 };
            var queue = new Queue<double>(new[] { 2.0, double.NaN, -0.0 });
            var listed = new Collection<long> { 5, 4 };
            var text = "bac";
            Console.WriteLine(set.Average());
            Console.WriteLine(set.LongCount());
            Console.WriteLine(set.MinBy(x => -x));
            Console.WriteLine(set.Max(x => (long)x));
            Console.WriteLine(queue.Sum());
            Console.WriteLine(queue.Min());
            Console.WriteLine(queue.Max());
            Console.WriteLine(listed.Sum());
            Console.WriteLine(listed.Where(x => x > 4).Average());
            Console.WriteLine(text.Max());
            Console.WriteLine(new HashSet<string> { "A" }.Contains("a", StringComparer.OrdinalIgnoreCase));
            Console.WriteLine(new HashSet<string>().Min());
            """;

        Parity.Intercepted(source);
    }

    // A T[] or List<T> the reference enumerates too; a List<T> subclass may enumerate as it likes, so it leaves.
    [Fact]
    public void ReducingTerminalOnAnArrayOrAListAnswersAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            var array = new[] { 3, 1, 2 };
            var none = new int[0];
            var list = new List<string?> { "b", null, "a" };
            List<int> odd = new Odd { 1, 2, 3 };
            foreach (var v in new[] { array, none })
            {
                Show(() => v.Sum(x => (long)x));
                Show(() => v.Average(x => (double)x));
                Show(() => v.Min(x => -x));
                Show(() => v.Max(x => x.ToString()));
                Show(() => v.MinBy(x => x % 2));
                Show(() => v.MaxBy(x => x % 2, Comparer<int>.Default));
                Show(() => v.LongCount());
                Show(() => v.LongCount(x => x > 1));
            }

            Show(() => list.Sum(x => x?.Length));
            Show(() => list.Max(x => x));
            Show(() => list.MinBy(x => x));
            Show(() => list.Sum(x => { if (list.Count < 4) list.Add("c"); return 1; }));
            Show(() => odd.Sum(x => x));
            Show(() => odd.LongCount());
            Show(() => new[] { new { A = 1 } }.Sum(x => x.A));
            Show(() => new[] { new { A = 1 } }.MaxBy(x => x.A));

            static void Show<T>(Func<T> answer)
            {
                try
                {
                    Console.WriteLine("= " + answer());
                }
                catch (Exception error)
                {
                    Console.WriteLine("! " + error.GetType().Name);
                }
            }

            sealed class Odd : List<int>, IEnumerable<int>
            {
                IEnumerator<int> IEnumerable<int>.GetEnumerator()
                {
                    yield return 40;
                }
            }
            """;

        Parity.Intercepted(source);
    }

    // Behind a Select to an anonymous type the site is generic: the terminal reaches the carrier by its interface.
    [Fact]
    public void ReducingTerminalAtAGenericSiteAnswersAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var v = new[] { 3, 1, 2 };
            Console.WriteLine(v.Select(x => new { x }).LongCount());
            Console.WriteLine(v.Select(x => new { x }).Sum(y => (long)y.x));
            Console.WriteLine(v.Select(x => new { x }).Average(y => y.x));
            Console.WriteLine(v.Select(x => new { x }).Max(y => y.x));
            Console.WriteLine(v.Select(x => new { x }).Select(y => (long)y.x).Sum());
            Console.WriteLine(v.Select(x => new { x }).Min(y => y.x.ToString()));
            Console.WriteLine(v.Select(x => new { x }).MinBy(y => y.x));
            Console.WriteLine(v.Select(x => new { x }).MaxBy(y => y.x, Comparer<int>.Default));
            Console.WriteLine(v.Where(x => x > 1).Select(x => new { x }).Contains(new { x = 2 }, null));
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void TheDefaultComparerAGivenOneAndEveryPlaceOfANaNAnswerAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var sets = new[]
            {
                new double[0], new[] { double.NaN }, new[] { double.NaN, -double.NaN },
                new[] { double.NaN, 1.0, 2.0 }, new[] { 1.0, double.NaN, 2.0 }, new[] { 2.0, 1.0, double.NaN },
                new[] { -0.0, 0.0 }, new[] { 0.0, -0.0 }, new[] { double.NegativeInfinity },
                new[] { double.PositiveInfinity }, new[] { 3.0, 9.0, 1.0, 9.0 },
            };
            foreach (var set in sets)
            {
                Show(() => set.Where(x => true).Max());
                Show(() => set.Where(x => true).Min());
                Show(() => set.Where(x => true).Select(x => (float)x).Max());
                Show(() => set.Where(x => true).Select(x => (float)x).Min());
                Show(() => set.Where(x => true).Max(x => x == 1.0 ? (double?)null : x));
                Show(() => set.Where(x => true).Min(x => x == 1.0 ? (double?)null : x));
                Show(() => set.Where(x => true).Max((IComparer<double>?)null));
                Show(() => set.Where(x => true).Min(Comparer<double>.Default));
                Show(() => set.Where(x => true).Max(new Reversed()));
                Show(() => set.Where(x => true).MinBy(x => -x, (IComparer<double>?)null));
                Show(() => set.Where(x => true).MaxBy(x => -x, new Reversed()));
                Show(() => set.Where(x => true).Contains(1.0, null));
                Show(() => set.Where(x => true).Contains(9.0, EqualityComparer<double>.Default));
            }

            static void Show<T>(Func<T> answer)
            {
                try
                {
                    var value = answer();
                    var bits = value is double d ? BitConverter.DoubleToInt64Bits(d).ToString() : string.Empty;
                    Console.WriteLine((value?.ToString() ?? "null") + " " + bits);
                }
                catch (InvalidOperationException) { Console.WriteLine("empty"); }
            }

            sealed class Reversed : IComparer<double>
            {
                public int Compare(double x, double y)
                {
                    Console.Write(x + "~" + y + " ");
                    return y.CompareTo(x);
                }
            }
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void TheIntegersComparedWithTheOperatorAnswerAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var sets = new[] { new int[0], new[] { 5 }, new[] { 3, -9, 200, 7, -9, 200 }, new[] { -1, 0, 1 } };
            foreach (var set in sets)
            {
                Show(() => set.Where(x => true).Select(x => (byte)x).Max());
                Show(() => set.Where(x => true).Select(x => (sbyte)x).Min());
                Show(() => set.Where(x => true).Select(x => (short)x).Max((IComparer<short>?)null));
                Show(() => set.Where(x => true).Select(x => (ushort)x).Min(Comparer<ushort>.Default));
                Show(() => (int)set.Where(x => true).Select(x => (char)x).Max());
                Show(() => set.Where(x => true).Select(x => (uint)x).Min());
                Show(() => set.Where(x => true).Select(x => (ulong)x).Max());
                Show(() => set.Where(x => true).Select(x => (nint)x).Min());
                Show(() => set.Where(x => true).Select(x => (nuint)x).Max());
                Show(() => set.Where(x => true).Select(x => (Int128)x).Min());
                Show(() => set.Where(x => true).Select(x => (UInt128)x).Max());
                Show(() => set.Where(x => true).Select(x => (byte)x).Max(new Reversed()));
            }

            static void Show<T>(Func<T> answer)
            {
                try
                {
                    Console.WriteLine(answer());
                }
                catch (InvalidOperationException) { Console.WriteLine("empty"); }
            }

            sealed class Reversed : IComparer<byte>
            {
                public int Compare(byte x, byte y)
                {
                    Console.Write(x + "~" + y + " ");
                    return y.CompareTo(x);
                }
            }
            """;

        Parity.Intercepted(source);
    }

    // The first element has a loop of its own: every shape of the walk, and no MoveNext behind the one that ended it.
    [Fact]
    public void TheLoopOfTheFirstElementAnswersCallsAndEnumeratesAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Collections.ObjectModel;
            using System.Linq;

            var sets = new[]
            {
                new int[0], new[] { 7 }, new[] { 5 }, new[] { 5, 5 }, new[] { int.MaxValue, int.MaxValue },
                new[] { int.MinValue, int.MinValue }, new[] { 5, 2, 9, 2, 9 }, new[] { 2, 5, 5, 8, 3, 1 },
            };
            foreach (var array in sets)
            {
                var list = new List<int>(array);
                var noisy = new Noisy();
                foreach (var one in array)
                {
                    noisy.Add(one);
                }

                Collection<int> seen = noisy;
                Show(() => array.Min(x => Traced(x)));
                Show(() => array.Max(x => (long)Traced(x)));
                Show(() => list.Min(x => x % 2 == 0 ? 1.0m : 1.00m));
                Show(() => list.Max(x => x % 2 == 0 ? 1.0m : 1.00m));
                Show(() => array.Min(x => x == 5 ? (decimal?)null : Traced(x)));
                Show(() => array.Max(x => (float)Traced(x)));
                Show(() => list.Min(x => x == 2 ? double.NaN : Traced(x)));
                Show(() => list.Max(x => x > 2 ? Traced(x).ToString() : null));
                Show(() => array.MinBy(x => Traced(x) % 3));
                Show(() => list.MaxBy(x => Traced(x) % 3));
                Show(() => array.MinBy(x => x == 5 || x == 2 ? null : (int?)Traced(x)));
                Show(() => list.MaxBy(x => x > 6 ? Traced(x).ToString() : null));
                Show(() => Bits(array.Average(x => x == 5 ? -0.0m : Traced(x) % 2 * 0.0m)));
                Show(() => list.Average(x => x == 5 ? (decimal?)null : Traced(x)));

                Show(() => seen.Min(x => Traced(x)));
                Show(() => seen.Max(x => (decimal)Traced(x)));
                Show(() => seen.Min(x => x == 5 ? (decimal?)null : Traced(x)));
                Show(() => seen.MaxBy(x => x == 5 ? null : (int?)Traced(x)));
                Show(() => seen.MinBy(x => Traced(x) % 3));
                Show(() => seen.Average(x => (decimal)Traced(x)));

                Show(() => array.Where(x => Traced(x) != 9).Min(x => x));
                Show(() => list.Where(x => Traced(x) > 100).Max(x => (decimal)x));
                Show(() => array.Where(x => x != 7).Select(x => Traced(x)).MaxBy(x => -x));
                Show(() => seen.Where((x, i) => i > 0).Average(x => (decimal)Traced(x)));
                Show(() => array.Where(x => x > 2).Min(new Reversed()));
                Show(() => seen.Where(x => x > 2).MaxBy(x => x % 4, new Reversed()));
                Show(() => list.Where(x => x > 2).MinBy(x => x % 4, (IComparer<int>?)null));
            }

            static int Traced(int x)
            {
                Console.Write(x + " ");
                return x;
            }

            static string Bits(decimal value) => string.Join(",", decimal.GetBits(value));

            static void Show<T>(Func<T> answer)
            {
                try
                {
                    Console.WriteLine("= " + (answer()?.ToString() ?? "null"));
                }
                catch (InvalidOperationException) { Console.WriteLine("empty"); }
            }

            sealed class Reversed : IComparer<int>
            {
                public int Compare(int x, int y)
                {
                    Console.Write(x + "~" + y + " ");
                    return y.CompareTo(x);
                }
            }

            sealed class Noisy : Collection<int>, IEnumerable<int>
            {
                IEnumerator<int> IEnumerable<int>.GetEnumerator()
                {
                    Console.Write("got ");
                    return new Steps(this);
                }
            }

            sealed class Steps(Collection<int> items) : IEnumerator<int>
            {
                private int _at = -1;

                public int Current => items[_at];

                object IEnumerator.Current => Current;

                public bool MoveNext()
                {
                    Console.Write("next ");
                    return ++_at < items.Count;
                }

                public void Reset() => throw new NotSupportedException();

                public void Dispose() => Console.Write("done ");
            }
            """;

        Parity.Intercepted(source);
    }
}

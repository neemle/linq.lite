using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CollectionRootGapTests
{
    [Fact]
    public void ASkipAndATakeBehindAnIndexedSelectCountInTheWalk()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var a = new[] { 1, 2, 3, 4, 5, 6 };
            var l = new List<int>(a);
            var calls = 0;
            Console.WriteLine(string.Join(",", a.Select((x, i) => x + i).Skip(1).Take(2).ToArray()));
            Console.WriteLine(string.Join(",", l.Select((x, i) => x + i).Skip(2).ToList()));
            Console.WriteLine(string.Join(",", new Own(a).Select((x, i) => x + i).Skip(4).ToArray()));
            Console.WriteLine(l.Select((x, i) => x + i).Take(2).Count());
            Console.WriteLine(a.Select((x, i) => x * i).Take(3).Sum());
            Console.WriteLine(a.Select((x, i) => x * i).Skip(1).Take(3).LongCount());
            Console.WriteLine(new HashSet<int>(a).Select((x, i) => x + i).Skip(1).Take(2).Sum());
            Console.WriteLine("abcdef".Select((x, i) => x + i).Skip(4).Count());
            Console.WriteLine(a.Select((x, i) => calls++).Skip(1).Take(2).Last() + " " + calls);
            Console.WriteLine(a.Select(x => x + 1).Select((x, i) => x + i).Skip(2).Take(9).Max());
            Console.WriteLine(string.Join(",", a.Where((x, i) => i > 0).Select((x, i) => x + i).Skip(1).Take(2)
                .ToList()));

            class Own : List<int>
            {
                public Own(IEnumerable<int> items) : base(items) { }
            }
            """,
            left:
            [
                "Select.Skip.Count LinkOutsideUnitTable",
                "Select.Skip.Take.Sum LinkOutsideUnitTable",
                "Select.Skip.ToArray LinkOutsideUnitTable",
            ]);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void ADictionaryViewWhoseOtherArgumentNeedsAConstraintIsNotWrittenOverItsElement()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            G.Run(new Dictionary<int, int?> { [1] = 2, [3] = null }, new Dictionary<string, Kept<string>>());
            Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());

            sealed class Kept<T> where T : class { }

            static class G
            {
                public static void Run<T, U>(Dictionary<T, T?> values, Dictionary<U, Kept<U>> kept)
                    where T : struct
                    where U : class
                {
                    Console.WriteLine(values.Keys.Count());
                    Console.WriteLine(values.Keys.ToArray().Length);
                    Console.WriteLine(values.Keys.Where(x => x.GetHashCode() > 1).Count());
                    Console.WriteLine(kept.Keys.Count());
                    Console.WriteLine(kept.Keys.Select(x => x.ToString()).ToList().Count);
                }
            }
            """,
            left:
            [
                "Count RootTypeNotSupported",
                "Count RootTypeNotSupported",
                "Select.ToList RootTypeNotSupported",
                "ToArray RootTypeNotSupported",
                "Where.Count RootTypeNotSupported",
            ]);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void ACountOfAUsersReadOnlyCollectionIsCountedByItsEnumerator()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            Console.WriteLine(new Bag().Select(x => Shown(x)).Count());
            Console.WriteLine(new Bag().Count());
            Console.WriteLine(new Bag().Select(x => Shown(x)).LongCount());
            Console.WriteLine(new Queue<int>([1, 2]).Select(x => Shown(x)).Count());

            static int Shown(int x)
            {
                Console.Write(x + " ");
                return x;
            }

            sealed class Bag : IReadOnlyCollection<int>
            {
                public int Count
                {
                    get { Console.Write("count "); return 9; }
                }

                public IEnumerator<int> GetEnumerator()
                {
                    yield return 1;
                    yield return 2;
                }

                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }
            """,
            left: ["Count LinkOutsideUnitTable"]);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void ABareLongCountOnlyStepsTheEnumeratorOfAForeignCollection()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            Console.WriteLine(new Steps().LongCount());
            Console.WriteLine(new Steps().Where(x => x > 1).LongCount());

            sealed class Steps : IEnumerable<int>, IEnumerator<int>
            {
                private int at;

                public int Current
                {
                    get
                    {
                        Console.WriteLine("read " + at);
                        return at;
                    }
                }

                object IEnumerator.Current => Current;

                public bool MoveNext() => ++at <= 3;

                public void Reset() => at = 0;

                public void Dispose() => Console.WriteLine("disposed");

                public IEnumerator<int> GetEnumerator() => this;

                IEnumerator IEnumerable.GetEnumerator() => this;
            }
            """);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void OfTypeToANullableValueOrToAnArrayOfThemTestsEachCellAsItsBoxConverts()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Linq;

            var mixed = new object?[,] { { 1, null, "x" }, { new int?[] { 1, null }, 2L, (1, 2) } };
            var maybes = new int?[,] { { 1, null }, { 3, 4 } };
            Console.WriteLine(mixed.OfType<int?>().Count());
            Console.WriteLine(mixed.OfType<int?[]>().Count());
            Console.WriteLine(mixed.OfType<string?[]>().Count());
            Console.WriteLine(mixed.OfType<string?[][]>().ToArray().Length);
            Console.WriteLine(mixed.OfType<(int, int)?>().ToArray().Length);
            Console.WriteLine(mixed.OfType<long?>().ToList().Count);
            Console.WriteLine(mixed.OfType<string?>().Last());
            Console.WriteLine(string.Join(",", maybes.OfType<int?>().ToArray()));
            Console.WriteLine(maybes.OfType<int?>().Where(x => x > 1).Count());
            Console.WriteLine(maybes.OfType<int>().Sum());
            """,
            left:
            [
                "Count RootTypeNotSupported",
                "ToArray RootTypeNotSupported",
            ]);

        Assert.Null(result.Failure);
    }
}

// A First that finds nothing throws in its caller as System.Linq does, at closed and at generic call sites.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class FirstMissThrowTests
{
    private const string Support = """
        static class Log
        {
            public static readonly List<string> Lines = new();

            public static bool Add(string line)
            {
                Lines.Add(line);
                return true;
            }

            public static void Case(string name, Func<object> run)
            {
                Lines.Clear();
                string answer;
                try
                {
                    answer = "" + run();
                }
                catch (ArgumentException e) when (Add("filter"))
                {
                    answer = e.GetType().Name + " " + e.ParamName;
                }
                catch (Exception e) when (Add("filter"))
                {
                    answer = e.GetType().Name + " " + e.Message;
                }

                Console.WriteLine(name + ": " + answer + " | " + string.Join(",", Lines));
            }
        }

        sealed class Open : IList<int>
        {
            private readonly List<int> _items;

            public Open(params int[] items) => _items = new List<int>(items);

            public int Count => _items.Count;
            public bool IsReadOnly => true;
            public int this[int index] { get => _items[index]; set => throw new NotSupportedException(); }

            public IEnumerator<int> GetEnumerator()
            {
                try
                {
                    foreach (var item in _items) yield return item;
                }
                finally
                {
                    Log.Add("disposed");
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public void Add(int item) => throw new NotSupportedException();
            public void Clear() => throw new NotSupportedException();
            public bool Contains(int item) => _items.Contains(item);
            public void CopyTo(int[] array, int index) => _items.CopyTo(array, index);
            public int IndexOf(int item) => _items.IndexOf(item);
            public void Insert(int index, int item) => throw new NotSupportedException();
            public bool Remove(int item) => throw new NotSupportedException();
            public void RemoveAt(int index) => throw new NotSupportedException();
        }

        sealed class Marked : List<int>
        {
        }
        """;

    private const string Usings =
        "using System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
        + "using System.Collections.ObjectModel;\nusing System.Linq;\n\n";

    private const string Roots = """
        for (var round = 0; round < 2; round++)
        {
            Log.Case("set", () => new HashSet<int>().First());
            Log.Case("set-found", () => new HashSet<int> { 4 }.First());
            Log.Case("set-null", () => ((HashSet<int>)null!).First());
            Log.Case("queue", () => new Queue<int>().First());
            Log.Case("stack", () => new Stack<int>().First());
            Log.Case("linked", () => new LinkedList<int>().First());
            Log.Case("collection", () => new Collection<int>().First());
            Log.Case("dictionary", () => new Dictionary<int, int>().First().Key);
            Log.Case("keys", () => new Dictionary<int, int>().Keys.First());
            Log.Case("values", () => new Dictionary<int, int>().Values.First());
            Log.Case("string", () => "".First());
            Log.Case("grid", () => new int[0, 0].Cast<int>().First());
            Log.Case("segment", () => new ArraySegment<int>(new int[2], 0, 0).First());
            Log.Case("segment-default", () => default(ArraySegment<int>).First());
            Log.Case("marked", () => new Marked().First());
            Log.Case("open", () => new Open().First(x => x > 0));
            Log.Case("open-miss", () => new Open(1, 2).First(x => Log.Add("p" + x) && x > 5));
            Log.Case("open-found", () => new Open(1, 2).First(x => Log.Add("p" + x) && x > 1));
            Log.Case("open-null-predicate", () => new Open(1).First((Func<int, bool>)null!));
            Log.Case("set-generic", () => G.OfSet(new HashSet<string>()));
            Log.Case("set-generic-miss", () => G.OfSet(new HashSet<int> { 1 }, x => x > 5));
            Log.Case("open-generic", () => G.OfOpen(new Open(1), x => x > 5));
            Log.Case("list-generic", () => G.OfList(new List<string>()));
        }

        static class G
        {
            public static T OfSet<T>(HashSet<T> source) => source.First();
            public static T OfSet<T>(HashSet<T> source, Func<T, bool> predicate) => source.First(predicate);
            public static int OfOpen(Open source, Func<int, bool> predicate) => source.First(predicate);
            public static T OfList<T>(List<T> source) => source.First();
        }

        """;

    private const string Carried = """
        var none = new int[0];
        var data = new[] { 3, 1, 4 };
        var list = new List<int>(data);
        var rows = Array.ConvertAll(data, x => new { V = x });
        var empty = Array.ConvertAll(none, x => new { V = x });
        for (var round = 0; round < 2; round++)
        {
            Log.Case("array", () => none.First());
            Log.Case("array-where", () => none.Where(x => x > 0).First());
            Log.Case("array-select", () => none.Select(x => x).First(x => true));
            Log.Case("array-chain", () => none.Where(x => x > 0).Select(x => x).First());
            Log.Case("list", () => new List<int>().First(x => true));
            Log.Case("list-where", () => list.Where(x => x > 9).First());
            Log.Case("where", () => rows.Where(x => x.V > 9).First().V);
            Log.Case("where-found", () => rows.Where(x => x.V > 3).First().V);
            Log.Case("where-empty", () => empty.Where(x => x.V > 0).First().V);
            Log.Case("select", () => data.Select(x => new { V = x }).First(y => Log.Add("p" + y.V) && y.V > 9).V);
            Log.Case("select-found", () => data.Select(x => new { V = x }).First(y => y.V > 3).V);
            Log.Case("select-empty", () => none.Select(x => new { V = x }).First(y => true).V);
            Log.Case("hidden", () => data.Select(x => new { x }).Select(a => a.x).First(v => v > 9));
            Log.Case("hidden-found", () => data.Select(x => new { x }).Select(a => a.x).First(v => v > 3));
            Log.Case("hidden-empty", () => none.Select(x => new { x }).Select(a => a.x).First());
            Log.Case("hidden-null", () => data.Select(x => new { x }).Select(a => a.x).First((Func<int, bool>)null!));
            Log.Case("list-hidden", () => list.Select(x => new { x }).Where(a => a.x > 9).First().x);
            Log.Case("generic-where", () => G.Where(data, x => x > 9));
            Log.Case("generic-where-found", () => G.Where(data, x => x > 3));
            Log.Case("generic-select", () => G.Select(data, x => x + 1, x => x > 9));
            Log.Case("generic-select-empty", () => G.Select(none, x => x + 1, x => true));
            Log.Case("generic-bare", () => G.Bare(new string[0]));
            Log.Case("range", () => Enumerable.Range(0, 0).First());
            Log.Case("repeat", () => Enumerable.Repeat(1, 0).First(x => true));
            Log.Case("ordered", () => data.OrderBy(x => x).First(x => x > 9));
            Log.Case("grouped", () => data.GroupBy(x => x).First(g => g.Key > 9).Key);
            Log.Case("many", () => data.SelectMany(x => new[] { x }).First(x => x > 9));
            Log.Case("concat", () => data.Concat(none).First(x => x > 9));
            Log.Case("skipped", () => data.Skip(9).First());
            Log.Case("taken", () => data.Where(x => x > 0).Take(0).First());
            Log.Case("defaulted", () => data.DefaultIfEmpty().First(x => x > 9));
            Log.Case("reversed", () => data.Reverse().First(x => x > 9));
            Log.Case("distinct", () => data.Distinct().First(x => x > 9));
            Log.Case("zipped", () => data.Zip(none).First().First);
        }

        static class G
        {
            public static T Where<T>(T[] source, Func<T, bool> predicate) => source.Where(predicate).First();
            public static U Select<T, U>(T[] source, Func<T, U> selector, Func<U, bool> predicate) =>
                source.Select(selector).First(predicate);
            public static T Bare<T>(T[] source) => source.First();
        }

        """;

    public static TheoryData<string, string[]> Cases => new()
    {
        { Roots, [Parity.Left("x.First()", "LinkOutsideUnitTable")] },
        {
            Carried,
            [
                Parity.Left("x.First()", "LinkOutsideUnitTable"),
                Parity.Left("x.First()", "LinkOutsideUnitTable"),
                Parity.Left("x.First()", "LinkOutsideUnitTable"),
                Parity.Left("x.DefaultIfEmpty().First()", "LinkOutsideUnitTable"),
            ]
        },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void AMissedFirstThrowsAfterTheWalkHasEnded(string calls, string[] left)
    {
        var generated = Parity.Intercepted(Usings + calls + Support, left: left);

        Assert.Contains("InvalidOperationException", generated.Output, StringComparison.Ordinal);
        Assert.Contains(generated.GeneratedSources, text => text.Contains("if (missing)", StringComparison.Ordinal));
    }
}

using Xunit;

namespace LinqLite.Integration.Tests;

// Throwing calls over a HashSet, a Queue, a Stack and List<T> subclasses in the speed build: bytes and frames.
public sealed class CollectionRootThrowTests
{
    private const string Shapes = """
        public sealed class Sealed(IEnumerable<int> items) : List<int>(items);

        public class Walked(IEnumerable<int> items) : List<int>(items), IEnumerable<int>
        {
            IEnumerator<int> IEnumerable<int>.GetEnumerator() => base.GetEnumerator();
        }
        """;

    private static readonly (string Name, int Count, string Call, string Classic, int Links)[] Calls =
    [
        ("empty First", 0, "s.First()", "Enumerable.First(s)", 1),
        ("empty Max", 0, "s.Max()", "Enumerable.Max(s)", 1),
        ("no First", 5, "s.First(none)", "Enumerable.First(s, none)", 1),
        ("throwing Count", 5, "s.Where(raise).Count()", "Enumerable.Count(Enumerable.Where(s, raise))", 2),
        ("throwing Sum", 5, "s.Select(map).Sum()", "Enumerable.Sum(Enumerable.Select(s, map))", 2),
        ("throwing ToList", 5, "s.Where(raise).ToList()", "Enumerable.ToList(Enumerable.Where(s, raise))", 2),
    ];

    [Theory]
    [InlineData("HashSet<int>")]
    [InlineData("Queue<int>")]
    [InlineData("Stack<int>")]
    [InlineData("Sealed")]
    [InlineData("Walked")]
    public void NoThrowOverACollectionRootCostsMoreThanTheSameSystemLinqCall(string root) => ThrowComparison.Holds(
        [.. Calls.Select((call, at) => new ThrowRow(
            root + " " + call.Name, call.Links, Members(root, call.Count, call.Call, call.Classic, at == 0)))],
        "-p:Configuration=Release");

    private static string Members(string root, int count, string call, string classic, bool declares)
    {
        var type = declares ? root : "Row0." + root;
        var declared = declares ? Shapes : string.Empty;
        type = root.EndsWith('>') ? root : type;
        return $$"""
            {{declared}}

            static void Fused({{type}} s, Func<int, bool> none, Func<int, bool> raise, Func<int, int> map) =>
                _ = {{call}};

            static void Linq({{type}} s, Func<int, bool> none, Func<int, bool> raise, Func<int, int> map) =>
                _ = {{classic}};

            public static Probe Make()
            {
                var s = new {{type}}(Items({{count}}));
                Func<int, bool> none = x => Calls.Hit(0) < 0;
                Func<int, bool> raise = x => Calls.Hit(1) == 3 ? throw new InvalidOperationException("boom") : true;
                Func<int, int> map = x => Calls.Hit(2) == 3 ? throw new InvalidOperationException("boom") : x;
                return new Probe(() => Fused(s, none, raise, map), () => Linq(s, none, raise, map));
            }

            private static int[] Items(int count)
            {
                var items = new int[count];
                for (var i = 0; i < count; i++) items[i] = i + 1;
                return items;
            }

            """;
    }
}

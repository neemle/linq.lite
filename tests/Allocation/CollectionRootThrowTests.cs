using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// Throwing calls over collection roots in the speed build: bytes and frames.
public sealed class CollectionRootThrowTests
{
    private const string Immutable = "System.Collections.Immutable.ImmutableArray";

    private const string Grid = "int[,]";

    private const string Wrapped = "System.Collections.ObjectModel.Collection<int>";

    private const string Pairs = """
        private static Dictionary<int, int> Pairs(int count)
        {
            var pairs = new Dictionary<int, int>();
            for (var i = 0; i < count; i++) pairs.Add(i + 1, i + 1);
            return pairs;
        }
        """;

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

    // Roots whose element is not int, or that are not made from one array: @ in make is the count of the row.
    [Theory]
    [InlineData("Dictionary<int, int>", "KeyValuePair<int, int>", "Pairs(@)")]
    [InlineData("Dictionary<int, int>.KeyCollection", "int", "Pairs(@).Keys")]
    [InlineData("Dictionary<int, int>.ValueCollection", "int", "Pairs(@).Values")]
    [InlineData("string", "char", "new string('a', @)")]
    [InlineData(Immutable + "<int>", "int", Immutable + ".Create(Items(@))")]
    [InlineData(Immutable + "<int>", "int", "default(" + Immutable + "<int>)")]
    [InlineData("ArraySegment<int>", "int", "new ArraySegment<int>(Items(@))")]
    [InlineData("ArraySegment<int>", "int", "default(ArraySegment<int>)")]
    [InlineData(Grid, "int", "new int[1, @]")]
    [InlineData("LinkedList<int>", "int", "new LinkedList<int>(Items(@))")]
    [InlineData(Wrapped, "int", "new " + Wrapped + "(Items(@))")]
    public void NoThrowOverATypedCollectionRootCostsMoreThanTheSameSystemLinqCall(
        string type, string element, string make) => ThrowComparison.Holds(
        [.. Calls.Where(call => Taken(type, make, call.Call)).Select(call => new ThrowRow(
            type + " " + call.Name,
            type == Grid ? call.Links + 1 : call.Links,
            Members(
                string.Empty, type, element, Made(make, call.Count),
                Read(type, call.Call), Classic(type, call.Classic))))],
        "-p:Configuration=Release");

    // A grid reaches Enumerable only through Cast, which is one more intercepted call of each row.
    private static string Read(string type, string call) =>
        type == Grid ? call.Replace("s.", "s.Cast<int>().", StringComparison.Ordinal) : call;

    private static string Made(string make, int count) =>
        make.Replace("@", count.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    // A bare First of an ImmutableArray<int> stays with ImmutableArrayExtensions: no generated code to compare.
    // A bare Max of a default instance is a case no real code writes: no row, by the owner's rule.
    private static bool Taken(string type, string make, string call) =>
        !(make.StartsWith("default(", StringComparison.Ordinal) && call == "s.Max()")
        && !(type.StartsWith(Immutable, StringComparison.Ordinal)
            && call.StartsWith("s.First(", StringComparison.Ordinal));

    // Where and Select of an ImmutableArray<int> are ImmutableArrayExtensions, which ClassicCalls leaves as written:
    // a pointer call is what no interceptor takes.
    private static string Classic(string type, string classic) => type == Grid
        ? classic
            .Replace("(s)", "(Enumerable.Cast<int>(s))", StringComparison.Ordinal)
            .Replace("(s, ", "(Enumerable.Cast<int>(s), ", StringComparison.Ordinal)
        : !type.StartsWith(Immutable, StringComparison.Ordinal) ? classic : classic
            .Replace("Enumerable.Where(s, raise)",
                Pointer("Func<int, bool>, IEnumerable<int>", "Where<int>") + "(s, raise)", StringComparison.Ordinal)
            .Replace("Enumerable.Select(s, map)",
                Pointer("Func<int, int>, IEnumerable<int>", "Select<int, int>") + "(s, map)", StringComparison.Ordinal);

    private static string Pointer(string rest, string method) =>
        "((delegate*<" + Immutable + "<int>, " + rest + ">)&System.Linq.ImmutableArrayExtensions." + method + ")";

    private static string Members(string root, int count, string call, string classic, bool declares)
    {
        var type = declares ? root : "Row0." + root;
        var declared = declares ? Shapes : string.Empty;
        type = root.EndsWith('>') ? root : type;
        return Members(declared, type, "int", "new " + type + "(Items(" + count + "))", call, classic);
    }

    private static string Members(
        string declared, string type, string element, string make, string call, string classic)
    {
        var mapped = element == "int" ? "x" : "1";
        var helpers = make.StartsWith("Pairs(", StringComparison.Ordinal) ? Pairs : string.Empty;
        return $$"""
            {{declared}}

            static void Fused({{type}} s, Func<{{element}}, bool> none, Func<{{element}}, bool> raise,
                Func<{{element}}, int> map) => _ = {{call}};

            static unsafe void Linq({{type}} s, Func<{{element}}, bool> none, Func<{{element}}, bool> raise,
                Func<{{element}}, int> map) => _ = {{classic}};

            public static Probe Make()
            {
                var s = {{make}};
                Func<{{element}}, bool> none = x => Calls.Hit(0) < 0;
                Func<{{element}}, bool> raise = x =>
                    Calls.Hit(1) == 3 ? throw new InvalidOperationException("boom") : true;
                Func<{{element}}, int> map = x =>
                    Calls.Hit(2) == 3 ? throw new InvalidOperationException("boom") : {{mapped}};
                return new Probe(() => Fused(s, none, raise, map), () => Linq(s, none, raise, map));
            }

            private static int[] Items(int count)
            {
                var items = new int[count];
                for (var i = 0; i < count; i++) items[i] = i + 1;
                return items;
            }

            {{helpers}}
            """;
    }
}

using System.Reflection;

AppDomain.CurrentDomain.UnhandledException += (_, e) => { Console.Error.WriteLine("FAIL: unhandled exception " + e.ExceptionObject); Environment.Exit(1); };

// Forces every support type into the assembly, then checks the lookup against the BCL's own arithmetic by reading its state.
int[] keys = { 1, 2, 3, 4, 5, 6, 7, 8, 2 };
string[] words = { "a", "B", "b", "c" };
var forced = keys.GroupBy(x => x).Select(g => g.Key).ToArray();
forced = keys.GroupBy(x => x, x => x * 2).Select(g => g.Key).ToArray();
var joined = keys.Join(keys, x => x, y => y, (x, y) => x + y).ToArray();
joined = keys.LeftJoin(keys, x => x, y => y, (x, y) => x + y).ToArray();
joined = keys.RightJoin(keys, x => x, y => y, (x, y) => x + y).ToArray();
joined = keys.GroupJoin(keys, x => x, y => y, (x, g) => x).ToArray();
var named = words.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Select(g => g.Key).ToArray();
var many = keys.Select(x => x + 1).ToArray();
if (forced.Length == 0 || joined.Length == 0 || named.Length == 0 || many.Length == 0) return Fail("the forced queries returned nothing");

const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
var lookupDefinition = typeof(Program).Assembly.GetType("LinqLiteLookup`2");
if (lookupDefinition == null) { Console.Error.WriteLine("SETUP: LinqLiteLookup was not emitted"); return 2; }
var lookupType = lookupDefinition.MakeGenericType(typeof(int), typeof(int));
var groupingType = typeof(Program).Assembly.GetType("LinqLiteGrouping`2")!.MakeGenericType(typeof(int), typeof(int));

object NewLookup(IEqualityComparer<int>? comparer) => Activator.CreateInstance(lookupType, Any, null, new object?[] { comparer }, null)!;
object? Grouping(object lookup, int key, bool create) => lookupType.GetMethod("GetGrouping", Any)!.Invoke(lookup, new object[] { key, create });
int TableLength(object lookup) => ((Array)lookupType.GetField("groupings", Any)!.GetValue(lookup)!).Length;
int ElementLength(object grouping) => ((Array)groupingType.GetField("elements", Any)!.GetValue(grouping)!).Length;
void Add(object grouping, int value) => groupingType.GetMethod("Add", Any)!.Invoke(grouping, new object[] { value });

// The table starts at seven slots and grows to 2n+1 when the count reaches its length.
var plain = NewLookup(null);
if (TableLength(plain) != 7) return Fail("the initial table has " + TableLength(plain) + " slots, not 7");
var expectedLengths = new Dictionary<int, int> { [7] = 7, [8] = 15, [15] = 15, [16] = 31, [31] = 31, [32] = 63 };
for (var key = 1; key <= 32; key++)
{
    Grouping(plain, key, true);
    if (expectedLengths.TryGetValue(key, out var length) && TableLength(plain) != length) return Fail("after " + key + " groups the table has " + TableLength(plain) + " slots, expected " + length);
}

// A group's element array starts at one element and doubles.
var growing = Grouping(NewLookup(null), 1, true)!;
foreach (var (added, length) in new[] { (1, 1), (2, 2), (3, 4), (4, 4), (5, 8), (8, 8), (9, 16), (17, 32) })
{
    while (((int)groupingType.GetField("count", Any)!.GetValue(growing)!) < added) Add(growing, 0);
    if (ElementLength(growing) != length) return Fail("a group of " + added + " elements has an array of " + ElementLength(growing) + ", expected " + length);
}

// A negative hash is masked: the same group is found again and no bucket index is negative.
var negative = NewLookup(new Negative());
var first = Grouping(negative, 1, true);
if (!ReferenceEquals(first, Grouping(negative, 1, false))) return Fail("a negative hash did not find its group again");

// The order of the comparer calls (hash, then equality in chain order, re-bucketing on growth) is the BCL's: compare with GroupBy over the same keys.
Log.Clear();
// The reference must be the framework's own GroupBy: the query is built as an expression tree (the rewriter never touches a query inside one) and compiled, so it calls System.Linq.
System.Linq.Expressions.Expression<Func<IGrouping<int, int>[]>> bclQuery = () => keys.GroupBy(x => x, new Negative()).ToArray();
var bclGroups = bclQuery.Compile()();
var viaBcl = bclGroups.Length;
var bclLog = Log.Join(";");
Log.Clear();
var lookup = NewLookup(new Negative());
foreach (var key in keys) Add(Grouping(lookup, key, true)!, key);
if (Log.Join(";") != bclLog) return Fail("the comparer calls differ from the BCL's:\nBCL:  " + bclLog + "\nlookup: " + Log.Join(";"));
if (viaBcl != 8) return Fail("unexpected BCL grouping");
Log.Clear();
Console.WriteLine("PASS: lookup table sizes, element arrays, hash mask and comparer order match the BCL");
return 0;

static int Fail(string message) { Console.Error.WriteLine("FAIL: " + message); return 1; }

internal static class Log
{
    internal static readonly List<string> Calls = new();
    internal static void Clear() => Calls.Clear();
    internal static void Add(string text) => Calls.Add(text);
    public static string Join(string separator) => string.Join(separator, Calls);
}

internal sealed class Negative : IEqualityComparer<int>
{
    public bool Equals(int x, int y) { Log.Add("eq(" + x + "," + y + ")"); return x == y; }
    public int GetHashCode(int value) { Log.Add("hash(" + value + ")"); return int.MinValue; }
}

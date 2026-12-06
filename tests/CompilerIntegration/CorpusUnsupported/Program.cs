using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

internal record Item(string Name, int Group, int Value);
internal static class Custom
{
    public static IEnumerable<int> Where(this int[] source, string marker) { yield return source.Length + marker.Length; }
}
internal static class Program
{
    static void Line<T>(string name, IEnumerable<T> values) => Console.WriteLine(name + ":" + string.Join(",", values));
    static void Value(string name, object value) => Console.WriteLine(name + ":" + Convert.ToString(value, CultureInfo.InvariantCulture));
    static void Error(string name, Action action) { try { action(); Console.WriteLine(name + ":none"); } catch (Exception e) { Console.WriteLine(name + ":" + e.GetType().Name); } }
    static IEnumerable<int> Deferred(List<int> source, int min) => source.Where(x => x > min).Select(x => x * 3);
    static void Main()
    {
        int[] a = { 4, 1, 3, 1, 2, 4 };
        int[] empty = Array.Empty<int>();
        List<int> list = new List<int>(a);
        IEnumerable<int> enumerable = list;
        string[] strings = { "b", null, "a", "b" };
        Item[] items = { new Item("a", 1, 2), new Item("b", 0, 3), new Item("c", 1, 2), new Item("d", 0, 3) };
        int limit = 2;
        Line("where", a.Where(x => x > limit));
        Line("select", a.Select(x => x * 2));
        Line("selectmany", a.SelectMany(x => new[] { x, -x }));
        Line("take", a.Take(3)); Line("skip", a.Skip(2));
        Line("take-negative", a.Take(-1)); Line("skip-negative", a.Skip(-1));
        Line("ordered", items.OrderBy(x => x.Group).ThenBy(x => x.Value).Select(x => x.Name));
        Line("ordered-desc", items.OrderByDescending(x => x.Group).ThenByDescending(x => x.Value).Select(x => x.Name));
        Line("stable", items.OrderBy(x => x.Value).Select(x => x.Name));
        Line("distinct", a.Distinct()); Line("reverse", a.Reverse());
        Line("array", enumerable.Where(x => x > 1).ToArray());
        Line("list", enumerable.Select(x => x + 1).ToList());
        Value("first", a.First()); Value("first-predicate", a.First(x => x > 2));
        Value("first-default", empty.FirstOrDefault()); Value("single", new[] { 7 }.Single());
        Error("first-empty", () => empty.First()); Error("single-empty", () => empty.Single());
        Error("single-many", () => a.Single()); Error("single-predicate-many", () => a.Single(x => x == 1));
        Value("any", a.Any(x => x > 3)); Value("all", a.All(x => x > 0));
        Value("all-empty", empty.All(x => x > 0)); Value("count", list.Count(x => x == 1));
        Value("sum", a.Sum()); Value("sum-empty", empty.Sum());
        Value("min", a.Min()); Value("max", a.Max()); Value("average", a.Average());
        Error("min-empty", () => empty.Min()); Error("max-empty", () => empty.Max()); Error("average-empty", () => empty.Average());
        Error("sum-overflow", () => new[] { int.MaxValue, 1 }.Sum());
        Value("contains", enumerable.Contains(3)); Value("missing", a.Contains(99));
        Line("nulls", strings.Where(x => x == null || x == "b").Select(x => x ?? "<null>"));
        Line("anonymous", items.Select(x => new { x.Name, Double = x.Value * 2 }).Where(x => x.Double > 4).Select(x => x.Name));
        Line("nested", a.Where(x => items.Any(y => y.Value == x)));
        var lazy = Deferred(list, limit); list.Add(8); limit = 10; Line("deferred", lazy);
        int threshold = 2; var captured = list.Where(x => x > threshold); threshold = 3; Line("capture", captured);
        Line("custom", a.Where("xyz"));
        IQueryable<int> queryable = a.AsQueryable(); Line("provider", queryable.Where(x => x > 2));
        Value("mixed-supported", a.Any()); Line("mixed-fallback", a.Where(x => x % 2 == 0));
        Line("string-order", strings.OrderBy(x => x));
        Value("nullable-sum", new int?[] { null, 2, 3 }.Sum());
        Value("nullable-average", new int?[] { null, 2, 4 }.Average());
        Value("nullable-min", new int?[] { null, null }.Min() == null);
        Error("null-source", () => Enumerable.Count((int[])null));
        Error("missing-first", () => a.First(x => x == 99));
        Value("null-first", strings.First() == null);
        Value("nullable-average-empty", new int?[] { null }.Average() == null);
        Line("distinct-null", strings.Distinct().Select(x => x ?? "<null>"));
        Line("nested-selectmany", items.SelectMany(x => a.Where(y => y == x.Value).Select(y => x.Name + y)));
        Line("partition-chain", list.Skip(1).Take(3).Reverse());
    }
}

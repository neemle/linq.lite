using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Differential cases for the set, key-selection, ordering, type-filter and partition families (batch 9). Every case prints its result and the observable
// trace (enumerator creation, MoveNext and dispose order of traced sources, comparer calls); Baseline and Soft must print the same lines.
internal static class FamilyLog
{
    internal static readonly List<string> Log = new();
    internal static string Take() { var text = string.Join(",", Log); Log.Clear(); return text; }
}

internal sealed class TracedSource<T> : IEnumerable<T>
{
    private readonly string name;
    private readonly T[] items;
    internal TracedSource(string name, params T[] items) { this.name = name; this.items = items; }
    public IEnumerator<T> GetEnumerator() { FamilyLog.Log.Add(name + ":get"); return Walk(); }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    private IEnumerator<T> Walk()
    {
        try { foreach (var item in items) { FamilyLog.Log.Add(name + ":next"); yield return item; } }
        finally { FamilyLog.Log.Add(name + ":dispose"); }
    }
}

internal sealed class TraceComparer : IEqualityComparer<int>
{
    public bool Equals(int x, int y) { FamilyLog.Log.Add("eq" + x + "," + y); return x % 10 == y % 10; }
    public int GetHashCode(int value) { FamilyLog.Log.Add("hash" + value); return value % 10; }
}

internal static partial class Program
{
    static void ErrorP(string name, Action action) { try { action(); Console.WriteLine(name + ":none"); } catch (ArgumentException e) { Console.WriteLine(name + ":" + e.GetType().Name + "(" + e.ParamName + ")"); } }
    static void Families()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 5, 4, 4, 9 };
        int[] empty = Array.Empty<int>();
        string[] words = { "b", null, "a", "b", null, "c" };
        Item[] items = { new Item("a", 1, 2), new Item("b", 0, 3), new Item("c", 1, 2), new Item("d", 0, 3), new Item("e", 2, 1) };
        IEqualityComparer<int> trace = new TraceComparer();
        IEqualityComparer<int> none = null;

        // Distinct comparer overloads and DistinctBy
        Line("distinct-comparer", a.Distinct(trace).ToArray()); Value("distinct-comparer-log", FamilyLog.Take());
        Line("distinct-null-comparer", a.Distinct(none).ToArray());
        Line("distinct-comparer-select", a.Distinct(trace).Select(x => x * 2).ToArray()); Value("distinct-comparer-select-log", FamilyLog.Take());
        Line("distinctby", items.DistinctBy(x => x.Group).Select(x => x.Name).ToArray());
        Line("distinctby-where", items.Where(x => x.Value > 1).DistinctBy(x => x.Value).Select(x => x.Name).ToList());
        Line("distinctby-strings", words.DistinctBy(x => x).ToArray());
        Line("distinctby-empty", empty.DistinctBy(x => x).ToArray());
        Line("distinctby-comparer", a.DistinctBy(x => x, trace).ToArray()); Value("distinctby-comparer-log", FamilyLog.Take());
        ErrorP("distinctby-null-source", () => ((int[])null).DistinctBy(x => x).ToArray());
        Value("distinctby-count", items.DistinctBy(x => x.Group).Count());
        Value("distinctby-first", items.DistinctBy(x => x.Group).First().Name);

        // Intersect, Except and the By forms: the second sequence is consumed on the first MoveNext, before the first sequence is enumerated
        IEnumerable<int> first = new TracedSource<int>("first", 4, 1, 3, 1, 2, 4);
        IEnumerable<int> second = new TracedSource<int>("second", 1, 5, 4, 4);
        Line("intersect", a.Intersect(b).ToArray());
        Line("intersect-traced", first.Intersect(second).ToArray()); Value("intersect-traced-log", FamilyLog.Take());
        Line("except", a.Except(b).ToArray());
        Line("except-traced", first.Except(second).ToArray()); Value("except-traced-log", FamilyLog.Take());
        Line("intersect-empty-second", a.Intersect(empty).ToArray());
        Line("except-empty-second", a.Except(empty).ToArray());
        Line("intersect-select", a.Where(x => x > 1).Intersect(b).Select(x => x * 3).ToArray());
        Line("except-select", a.Except(b).Select(x => x * 3).ToList());
        Line("intersect-comparer", a.Intersect(b, trace).ToArray()); Value("intersect-comparer-log", FamilyLog.Take());
        Line("except-comparer", a.Except(b, trace).ToArray()); Value("except-comparer-log", FamilyLog.Take());
        Value("intersect-any", first.Intersect(second).Any()); Value("intersect-any-log", FamilyLog.Take());
        Value("except-count", a.Except(b).Count());
        Line("intersectby", items.IntersectBy(b, x => x.Value + 1).Select(x => x.Name).ToArray());
        Line("exceptby", items.ExceptBy(b, x => x.Value + 1).Select(x => x.Name).ToArray());
        Line("exceptby-traced", items.ExceptBy(second, x => x.Value + 1).Select(x => x.Name).ToArray()); Value("exceptby-traced-log", FamilyLog.Take());
        ErrorP("intersect-null-second", () => a.Intersect((int[])null).ToArray());
        ErrorP("except-null-source", () => ((int[])null).Except(b).ToArray());
        Line("take-then-intersect", a.Take(0).Intersect(second).ToArray()); Value("take-then-intersect-log", FamilyLog.Take());

        // Union and UnionBy
        Line("union", a.Union(b).ToArray());
        Line("union-list", a.Union(b).ToList());
        Line("union-select", a.Union(b).Select(x => x + 1).ToArray());
        Line("unionby", items.UnionBy(items.Reverse().ToArray(), x => x.Group).Select(x => x.Name).ToArray());
        Line("union-comparer", a.Union(b, trace).ToArray()); Value("union-comparer-log", FamilyLog.Take());
        ErrorP("union-null-second", () => a.Union((int[])null).ToArray());

        // MinBy and MaxBy
        Value("minby", items.MinBy(x => x.Value).Name);
        Value("maxby", items.MaxBy(x => x.Value).Name);
        Value("minby-group", items.MinBy(x => x.Group).Name);
        Value("maxby-group", items.MaxBy(x => x.Group).Name);
        Value("minby-where", items.Where(x => x.Value > 1).MinBy(x => x.Group).Name);
        Value("minby-empty-reference", items.Where(x => x.Value > 100).MinBy(x => x.Group) == null);
        Error("minby-empty-value", () => empty.MinBy(x => x));
        Error("maxby-empty-value", () => empty.MaxBy(x => x));
        Value("maxby-ints", a.MaxBy(x => x % 4));
        ErrorP("minby-null-source", () => ((Item[])null).MinBy(x => x.Value));
        Value("minby-comparer", items.MinBy(x => x.Name, StringComparer.Ordinal).Name);

        // Order and OrderDescending
        Line("order", a.Order().ToArray());
        Line("order-descending", a.OrderDescending().ToArray());
        Line("order-strings", words.Where(x => x != null).Order().ToArray());
        Line("order-select", a.Order().Select(x => x * 2).ToList());
        Line("order-empty", empty.Order().ToArray());
        ErrorP("order-null", () => ((int[])null).Order().ToArray());

        // OfType and Cast over non-generic and object sources
        object[] objects = { 1, "a", 2, null, 3.5, "b", 7 };
        IEnumerable nongeneric = new ArrayList { 1, 2, 3 };
        IEnumerable mixed = new ArrayList { 1, "x", 2 };
        Line("oftype-int", objects.OfType<int>().ToArray());
        Line("oftype-string", objects.OfType<string>().ToArray());
        Line("oftype-nongeneric", mixed.OfType<int>().ToArray());
        Line("oftype-select", objects.OfType<int>().Select(x => x * 2).ToArray());
        Line("cast-nongeneric", nongeneric.Cast<int>().ToArray());
        Line("cast-select", nongeneric.Cast<int>().Select(x => x + 1).ToList());
        Error("cast-invalid", () => mixed.Cast<int>().ToArray());
        Line("cast-reference", objects.Where(x => x == null || x is string).Cast<string>().ToArray());
        ErrorP("oftype-null-source", () => ((IEnumerable)null).OfType<int>().ToArray());
        Value("oftype-count", objects.OfType<int>().Count());

        // SkipLast and TakeLast
        IEnumerable<int> traced = new TracedSource<int>("t", 1, 2, 3, 4, 5);
        Line("skiplast", a.SkipLast(2).ToArray());
        Line("skiplast-zero", a.SkipLast(0).ToArray());
        Line("skiplast-negative", a.SkipLast(-3).ToArray());
        Line("skiplast-all", a.SkipLast(100).ToArray());
        Line("skiplast-select", a.SkipLast(1).Select(x => x * 2).ToList());
        Line("skiplast-where", a.Where(x => x > 1).SkipLast(2).ToArray());
        Line("skiplast-traced", traced.SkipLast(2).ToArray()); Value("skiplast-traced-log", FamilyLog.Take());
        Line("takelast", a.TakeLast(2).ToArray());
        Line("takelast-zero", a.TakeLast(0).ToArray());
        Line("takelast-negative", a.TakeLast(-1).ToArray());
        Line("takelast-all", a.TakeLast(100).ToArray());
        Line("takelast-where", a.Where(x => x > 1).TakeLast(2).ToArray());
        Line("takelast-select", a.Select(x => x * 2).TakeLast(3).ToList());
        Line("takelast-traced", traced.TakeLast(2).ToArray()); Value("takelast-traced-log", FamilyLog.Take());
        Line("takelast-then-select", a.TakeLast(3).Select(x => x * 2).ToArray());
        ErrorP("takelast-null", () => ((int[])null).TakeLast(1).ToArray());

        // Shapes that stay on the BCL (documented fallbacks): re-entering the loop after the source ended, or index/range arguments
        Line("append", a.Append(9).ToArray());
        Line("prepend", a.Prepend(9).Select(x => x + 1).ToArray());
        Line("defaultifempty", empty.DefaultIfEmpty(7).ToArray());
        Line("defaultifempty-nonempty", a.DefaultIfEmpty().ToArray());
        Line("chunk", a.Chunk(3).Select(c => c.Length).ToArray());
        Value("elementat-index", a.ElementAt(^1));
        Line("take-range", a.Take(1..3).ToArray());
    }
}

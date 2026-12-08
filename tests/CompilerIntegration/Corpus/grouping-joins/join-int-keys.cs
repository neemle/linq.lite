#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): Join over an int key with an array as inner sequence: the groups laid out behind a table of int keys; pairs, their order, empty sides, null operands and exceptions must be the BCL's.
internal static partial class Program
{
    private sealed record PersonB11(int Id, string Name);

    [CorpusEntry] static void BatchB11()
    {
        var data = new int[400]; for (var i = 0; i < data.Length; i++) data[i] = (i * 7919) % 1000;
        var other = new int[250]; for (var i = 0; i < other.Length; i++) other[i] = (i * 31) % 1000;
        var small = new[] { 4, 1, 3, 1, 2, 4, 14, 9 };
        var small2 = new[] { 4, 2, 7, 9, 9, 1 };
        var wideKeys = new[] { 1, 1 << 20, -(1 << 20), 5, 1 << 30, 7, 5 };
        var wideKeys2 = new[] { 5, 1 << 30, 99, -(1 << 20), 5 };
        var extreme = new[] { int.MinValue, 0, int.MaxValue, 5, int.MinValue };
        var extreme2 = new[] { int.MaxValue, 5, int.MinValue, int.MinValue };
        var empty = new int[0];
        int[]? nullArray = null;
        var people = new[] { new PersonB11(1, "ann"), new PersonB11(2, "bob"), new PersonB11(2, "bea"), new PersonB11(3, "cy") };
        var orders = new[] { (1, "pen"), (2, "ink"), (2, "pad"), (4, "cap"), (1, "cup") };
        var lother = new List<int>(other);
        Outcome("b11-join-large-toarray", () => Show(data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).ToArray()));
        Outcome("b11-join-large-count", () => Show(data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).Count()));
        Outcome("b11-join-large-tolist", () => Show(data.Join(other, x => x % 500, y => y % 500, (x, y) => x * 3 - y).ToList()));
        Outcome("b11-join-small", () => Show(small.Join(small2, x => x, y => y, (x, y) => x * 100 + y).ToArray()));
        Outcome("b11-join-small-dup-order", () => Show(small2.Join(small, x => x, y => y, (x, y) => x * 100 + y).ToArray()));
        Outcome("b11-join-wide", () => Show(wideKeys.Join(wideKeys2, x => x, y => y, (x, y) => x - y).ToArray()));
        Outcome("b11-join-extreme", () => Show(extreme.Join(extreme2, x => x, y => y, (x, y) => (long)x + y).ToArray()));
        Outcome("b11-join-empty-inner", () => Show(small.Join(empty, x => x, y => y, (x, y) => x + y).ToArray()));
        Outcome("b11-join-empty-outer", () => Show(empty.Join(small, x => x, y => y, (x, y) => x + y).ToArray()));
        Outcome("b11-join-no-match", () => Show(small.Join(wideKeys2, x => x, y => y, (x, y) => x + y).ToArray()));
        Outcome("b11-join-first", () => Show(data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).First()));
        Outcome("b11-join-sum", () => Show(data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).Sum()));
        Outcome("b11-join-any", () => Show(data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).Any()));
        Outcome("b11-join-list-outer", () => Show(new List<int>(data).Join(other, x => x % 500, y => y % 500, (x, y) => x + y).ToArray()));
        Outcome("b11-join-where-before", () => Show(data.Where(x => x % 3 == 0).Join(other, x => x % 500, y => y % 500, (x, y) => x + y).ToArray()));
        Outcome("b11-join-select-after", () => Show(data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).Select(v => v * 2).ToArray()));
        Outcome("b11-join-records", () => Show(people.Join(orders, p => p.Id, o => o.Item1, (p, o) => p.Name + ":" + o.Item2).ToArray()));
        Outcome("b11-join-records-sparse-inner", () => Show(orders.Join(people, o => o.Item1, p => p.Id, (o, p) => o.Item2 + "/" + p.Name).ToArray()));
        Outcome("b11-join-traced-outer", () => Show(new TracedSource<int>("t", 4, 9, 2).Join(small2, x => T("ok", x), y => y, (x, y) => T("rs", x * 10 + y)).ToArray())); Value("b11-join-traced-outer-log", TakeLog());
        Outcome("b11-join-inner-key-throws", () => Show(small.Join(small2, x => x, y => y == 7 ? throw new InvalidOperationException("ik7") : y, (x, y) => x + y).ToArray()));
        Outcome("b11-join-outer-key-throws", () => Show(small.Join(small2, x => x == 3 ? throw new InvalidOperationException("ok3") : x, y => y, (x, y) => x + y).ToArray()));
        Outcome("b11-join-result-selector-throws", () => Show(small.Join(small2, x => x, y => y, (x, y) => y == 9 ? throw new InvalidOperationException("rs9") : x + y).ToArray()));
        Outcome("b11-join-null-outer", () => Show(nullArray!.Join(small, x => x, y => y, (x, y) => x + y).ToArray()));
        Outcome("b11-join-null-inner", () => Show(small.Join(nullArray!, x => x, y => y, (x, y) => x + y).ToArray()));
        Outcome("b11-join-null-selector", () => Show(small.Join(small2, (Func<int, int>)null!, y => y, (x, y) => x + y).ToArray()));
        // The result selector changes the inner array while the join runs: the groups were built before.
        var inner = new[] { 1, 2, 3, 2 };
        Outcome("b11-join-result-selector-changes-inner", () => Show(small.Join(inner, x => x, y => y, (x, y) => SetAtB11(inner, 1, 99, x * 10 + y)).ToArray()));
        // An inner key selector that has an effect keeps the Lookup.
        var calls = 0;
        Outcome("b11-join-impure-inner-key", () => { calls = 0; var r = small.Join(small2, x => x, y => { calls++; return y; }, (x, y) => x + y).ToArray(); return Show(r) + "/" + calls; });
        Outcome("b11-join-key-selector-negative", () => Show(small.Join(small2, x => -x, y => -y, (x, y) => x + y).ToArray()));
        var third = new[] { 2, 4, 4, 9, 1 };
        Outcome("b11-join-two-joins", () => Show(small.Join(small2, x => x, y => y, (x, y) => x * 10 + y).Join(third, v => v % 7, z => z, (v, z) => v + z).ToArray()));
        Outcome("b11-join-two-joins-count", () => Show(small.Join(small2, x => x, y => y, (x, y) => x * 10 + y).Join(third, v => v % 7, z => z, (v, z) => v + z).Count()));
        Outcome("b11-join-then-groupjoin", () => Show(small.Join(small2, x => x, y => y, (x, y) => x + y).GroupJoin(third, v => v % 5, z => z, (v, zs) => v * 100 + zs.Count()).ToArray()));
        Outcome("b11-join-where-join", () => Show(small.Where(x => x > 1).Join(small2, x => x, y => y, (x, y) => x * 10 + y).Join(third, v => v % 7, z => z, (v, z) => v + z).ToArray()));
        Outcome("b11-join-captured", () => { var shift = 3; return Show(small.Join(small2, x => x + shift, y => y + shift, (x, y) => x + y).ToArray()); });
    }

    private static int SetAtB11(int[] array, int index, int value, int result) { array[index] = value; return result; }
}

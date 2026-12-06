#!/bin/sh
# Run inside the integration container after docker/test/stage.sh has built the host.
set -eu
host=/work/src/Linq.Lite.Build/bin/Debug/net10.0/Linq.Lite.Build.dll
case_dir=$(mktemp -d)
trap 'rm -rf "$case_dir"' EXIT
mkdir -p "$case_dir/fixture" "$case_dir/escape"
cat > "$case_dir/fixture/Program.cs" <<'CS'
using System;
using System.Collections.Generic;
using System.Linq;
class Program {
    static IEnumerable<int> Trace() { Console.WriteLine("open"); yield return 2; Console.WriteLine("next"); yield return 3; Console.WriteLine("closed"); }
    static void Line<T>(IEnumerable<T> values) => Console.WriteLine(string.Join(",", values));
    static void Main() {
        int[] values = { 1, 2, 3, 4 }; int offset = 1;
        foreach (var x in values.Where((x, i) => { Console.WriteLine("w" + x + ":" + i); return x > i; }).Select((x, i) => { Console.WriteLine("s" + x + ":" + i); return x + i + offset; }).Take(2)) Console.WriteLine("v" + x);
        foreach (var x in values.Skip(1).Distinct().Reverse()) Console.WriteLine("r" + x);
        foreach (var x in values.SelectMany(x => new[] { x, -x }).Concat(new[] { 9 })) Console.WriteLine("m" + x);
        foreach (var x in values.Zip(new[] { 3, 5 }, (x, y) => x + y)) Console.WriteLine("z" + x);
        foreach (var x in Trace().Where(x => { Console.WriteLine("filter" + x); return true; }).Select(x => x + offset)) Console.WriteLine("t" + x);
        foreach (var x in Trace().Distinct().Reverse()) Console.WriteLine("b" + x);
        Line(Trace().Where(x => { Console.WriteLine("join-filter" + x); return true; }).Select(x => x * 2));
        foreach (var x in values.OrderBy(x => { Console.WriteLine("key" + x); return x % 2; }).ThenByDescending(x => x).Select(x => x * 2)) Console.WriteLine("o" + x);
        Line(new string[] { "b", null, "a", "b" }.OrderBy(x => x).Select(x => x));
        Line(new[] { 1.0, double.NaN, -0.0, 0.0 }.OrderBy(x => x).Select(x => x));
        Line(values.Where(x => x > 1).Select(x => x * 3).OrderBy(x => x % 4).Select(x => x + 1));
        Line(values.Select(x => new { Value = x * 2 }).Where(x => x.Value > 3).Select(x => x.Value));
        Line(values.Where(x => values.Any(y => { Console.WriteLine("nested:" + x + ":" + y); return x == y; })).Select(x => x * 2));
        try { foreach (var x in ((int[])null).Where(x => true)) Console.WriteLine(x); } catch (ArgumentNullException e) { Console.WriteLine("null:" + e.ParamName); }
        foreach (var x in values.Take(-1)) Console.WriteLine("bad" + x);
        foreach (var x in from x in values where x > 2 select x * 2) Console.WriteLine("q" + x);
    }
}
CS
cat > "$case_dir/escape/Program.cs" <<'CS'
using System;
using System.Linq;
class Sink { public virtual void Pass(System.Collections.Generic.IEnumerable<int> values) => Console.WriteLine(string.Join(",", values)); }
class CountSink : Sink { public override void Pass(System.Collections.Generic.IEnumerable<int> values) => Console.WriteLine("virtual-count:" + values.Count()); }
class Program {
    static void CountIt(System.Collections.Generic.IEnumerable<int> values) => Console.WriteLine("passed-count:" + values.Count());
    static void Ordered(IOrderedEnumerable<int> values) => Console.WriteLine("ordered:" + string.Join(",", values));
    static void Ordered(System.Collections.Generic.IEnumerable<int> values) => Console.WriteLine("other:" + string.Join(",", values));
    static void Line(System.Collections.Generic.IEnumerable<int> values) => Console.WriteLine("query:" + string.Join(",", values));
    static void Main() {
        var q = new[] { 1, 2 }.Select(x => { Console.WriteLine("selected:" + x); return x; });
        Console.WriteLine("count:" + q.Count());
        Console.WriteLine("any:" + q.Any());
        CountIt(new[] { 1, 2 }.Select(x => { Console.WriteLine("count-map:" + x); return x; }));
        Sink sink = new CountSink(); sink.Pass(new[] { 1, 2 }.Select(x => { Console.WriteLine("virtual-map:" + x); return x; }));
        Ordered(new[] { 2, 1 }.OrderBy(x => x));
        Line(from x in new[] { 1, 2, 3 } where x > 1 orderby x descending select x * 2);
        foreach (var x in new[] { 1, 2 }.Concat(new[] { 3 }).Skip(1)) Console.WriteLine("compound:" + x);
        foreach (var x in new[] { 1, 2, 3 }.Select(x => { Console.WriteLine("map:" + x); return x; }).Skip(2)) Console.WriteLine("last:" + x);
    }
}
CS
for mode in Baseline Soft Strict; do
    dotnet "$host" "$mode" "$case_dir/fixture" "$case_dir/$mode" supported
    dotnet "$case_dir/$mode/Fixture.dll" > "$case_dir/$mode.txt"
done
cmp "$case_dir/Baseline.txt" "$case_dir/Soft.txt"
cmp "$case_dir/Baseline.txt" "$case_dir/Strict.txt"
dotnet "$host" Baseline "$case_dir/escape" "$case_dir/escape-base" supported
dotnet "$host" Soft "$case_dir/escape" "$case_dir/escape-soft" supported
dotnet "$case_dir/escape-base/Fixture.dll" > "$case_dir/escape-base.txt"
dotnet "$case_dir/escape-soft/Fixture.dll" > "$case_dir/escape-soft.txt"
cmp "$case_dir/escape-base.txt" "$case_dir/escape-soft.txt"
if dotnet "$host" Strict "$case_dir/escape" "$case_dir/escape-strict" supported; then
    echo 'escaping sequence unexpectedly passed Strict' >&2; exit 1
fi
grep -q 'escaping deferred sequence' "$case_dir/escape-soft/report.json"
grep -q 'partitioning a compound iterator' "$case_dir/escape-soft/report.json"
echo 'PASS: deferred foreach differential and escaping fallback'

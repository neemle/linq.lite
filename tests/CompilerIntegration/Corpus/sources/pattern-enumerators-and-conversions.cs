#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 2: sources whose public GetEnumerator is not the IEnumerable<T> implementation (the BCL enumerates the interface), and locals that need a user-defined implicit conversion (the BCL converts when its own call is reached).
internal static partial class Program
{
    [CorpusEntry] static void BatchB2()
    {
        var split = new SplitSourceB2(1, 2, 3, 4, 5);
        var splitStruct = new SplitStructB2(7, 8, 9);
        IEnumerable<int> ifaceSplit = split;
        Outcome("b2-iface-toarray", () => Show(split.Where(x => T("w", x) > 1).ToArray())); Value("b2-iface-toarray-log", TakeLog());
        Outcome("b2-iface-select-list", () => Show(split.Select(x => x * 2).ToList()));
        Outcome("b2-iface-count", () => Show(split.Where(x => x > 1).Count()));
        Outcome("b2-iface-any", () => Show(split.Any(x => x > 100)));
        Outcome("b2-iface-sum", () => Show(split.Sum(x => x)));
        Outcome("b2-iface-first", () => Show(split.First(x => x > 1)));
        Outcome("b2-iface-contains", () => Show(split.Where(x => true).Contains(5)));
        Outcome("b2-iface-todictionary", () => Show(split.ToDictionary(x => x).Count));
        Outcome("b2-iface-orderby", () => Show(split.OrderByDescending(x => x).ToArray()));
        Outcome("b2-iface-distinct", () => Show(split.Distinct().ToArray()));
        Outcome("b2-iface-elementat", () => Show(split.Where(x => x > 0).ElementAt(1)));
        Outcome("b2-iface-tohashset", () => Show(split.Where(x => x > 0).ToHashSet()));
        Outcome("b2-iface-bare-tolist", () => Show(split.ToList()));
        Outcome("b2-iface-aggregate", () => Show(split.Aggregate((x, y) => x * 10 + y)));
        Outcome("b2-struct-toarray", () => Show(splitStruct.Where(x => T("w", x) > 7).ToArray())); Value("b2-struct-toarray-log", TakeLog());
        Outcome("b2-struct-select-count", () => Show(splitStruct.Select(x => x + 1).Count()));
        Outcome("b2-struct-sum", () => Show(splitStruct.Sum()));
        Outcome("b2-struct-todictionary", () => Show(splitStruct.ToDictionary(x => x, x => x * 2).Count));
        Outcome("b2-struct-max", () => Show(splitStruct.Where(x => true).Max()));
        Outcome("b2-iface-null-pred", () => Show(split.Where((Func<int, bool>)null!).ToArray()));

        int[] a = { 4, 1, 3, 1, 2, 4, 14 }; var la = new List<int>(a);
        var take2 = new ConvB2(2); var skip1 = new ConvB2(1); var idx3 = new ConvB2(3);
        ConvB2.Calls = 0;
        Outcome("b2-conv-take", () => Show(la.Where(x => x > 0).Take(take2).ToArray())); Value("b2-conv-take-calls", ConvB2.Calls);
        ConvB2.Calls = 0;
        Outcome("b2-conv-skip-take", () => Show(a.Where(x => x > 0).Skip(skip1).Take(take2).ToArray())); Value("b2-conv-skip-take-calls", ConvB2.Calls);
        ConvB2.Calls = 0;
        Outcome("b2-conv-null-source", () => Show(((int[])null!).Where(x => x > 0).Take(take2).ToArray())); Value("b2-conv-null-source-calls", ConvB2.Calls);
        ConvB2.Calls = 0;
        Outcome("b2-conv-null-pred-first", () => Show(a.Where((Func<int, bool>)null!).Take(take2).ToArray())); Value("b2-conv-null-pred-first-calls", ConvB2.Calls);
        ConvB2.Calls = 0;
        Outcome("b2-conv-elementat", () => Show(a.Where(x => x > 0).ElementAt(idx3))); Value("b2-conv-elementat-calls", ConvB2.Calls);
        ConvB2.Calls = 0;
        Outcome("b2-conv-select-take-count", () => Show(a.Select(x => x + 1).Take(take2).Count())); Value("b2-conv-select-take-count-calls", ConvB2.Calls);
        // Last and ElementAt over a Skip and Take window of an array: the partition is an IList<T>, the element is read by index.
        Outcome("b2-arr-window-last", () => Show(a.Skip(1).Take(4).Last())); Value("b2-arr-window-last-log", TakeLog());
        Outcome("b2-arr-window-lastordefault", () => Show(a.Skip(2).LastOrDefault()));
        Outcome("b2-arr-window-last-empty", () => Show(a.Skip(50).Take(3).Last()));
        Outcome("b2-arr-window-lastordefault-empty", () => Show(a.Skip(50).LastOrDefault()));
        Outcome("b2-arr-window-last-take-beyond", () => Show(a.Take(100).Last()));
        Outcome("b2-arr-window-last-take-zero", () => Show(a.Take(0).LastOrDefault()));
        Outcome("b2-arr-window-last-skip-take-skip", () => Show(a.Skip(1).Take(5).Skip(2).Last()));
        Outcome("b2-arr-window-elementat", () => Show(a.Skip(1).Take(4).ElementAt(2)));
        Outcome("b2-arr-window-elementat-past", () => Show(a.Skip(1).Take(4).ElementAt(4)));
        Outcome("b2-arr-window-elementat-negative", () => Show(a.Skip(1).ElementAt(-1)));
        Outcome("b2-arr-window-elementatordefault", () => Show(a.Skip(3).ElementAtOrDefault(2)));
        Outcome("b2-arr-window-elementatordefault-past", () => Show(a.Take(3).ElementAtOrDefault(20)));
        Outcome("b2-arr-window-elementat-select", () => Show(a.Skip(1).Select(x => T("s", x) * 3).Take(4).ElementAt(1))); Value("b2-arr-window-elementat-select-log", TakeLog());
        Outcome("b2-arr-window-last-select", () => Show(a.Take(5).Select(x => T("s", x) * 3).Last())); Value("b2-arr-window-last-select-log", TakeLog());
        Outcome("b2-arr-window-null-source", () => Show(((int[])null!).Skip(1).Last()));
        // Last with a predicate over iterators that are not lists, and terminals of an ordering followed by Where.
        Outcome("b2-last-pred-select", () => Show(a.Select(x => T("s", x)).Last(v => T("p", v) > 3))); Value("b2-last-pred-select-log", TakeLog());
        Outcome("b2-lastordefault-pred-default-select", () => Show(la.Select(x => T("s", x)).LastOrDefault(v => T("p", v) > 100, -1))); Value("b2-lastordefault-pred-default-select-log", TakeLog());
        Outcome("b2-last-pred-where", () => Show(a.Where(x => T("w", x) % 2 == 0).Last(v => T("p", v) > 3))); Value("b2-last-pred-where-log", TakeLog());
        Outcome("b2-last-pred-where-none", () => Show(a.Where(x => T("w", x) > 0).LastOrDefault(v => T("p", v) > 100, -1))); Value("b2-last-pred-where-none-log", TakeLog());
        Outcome("b2-last-pred-where-throw", () => Show(a.Where(x => T("w", x) > 100).Last(v => T("p", v) > 3))); Value("b2-last-pred-where-throw-log", TakeLog());
        Outcome("b2-last-pred-select-where", () => Show(a.Select(x => x * 2).Where(x => T("w", x) > 2).Last(v => v % 4 == 0)));
        Outcome("b2-ord-where-first", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).First())); Value("b2-ord-where-first-log", TakeLog());
        Outcome("b2-ord-where-firstordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 100).FirstOrDefault(-3))); Value("b2-ord-where-firstordefault-log", TakeLog());
        Outcome("b2-ord-where-last", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last())); Value("b2-ord-where-last-log", TakeLog());
        Outcome("b2-ord-where-lastordefault", () => Show(a.OrderByDescending(x => T("ok", x)).Where(v => T("w", v) > 100).LastOrDefault())); Value("b2-ord-where-lastordefault-log", TakeLog());
        Outcome("b2-ord-where-last-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last(v => T("p", v) > 3))); Value("b2-ord-where-last-pred-log", TakeLog());
        Outcome("b2-ord-where-contains", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Contains(14))); Value("b2-ord-where-contains-log", TakeLog());
        Outcome("b2-ord-where-elementat", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAt(2))); Value("b2-ord-where-elementat-log", TakeLog());
        Outcome("b2-ord-where-elementatordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAtOrDefault(20))); Value("b2-ord-where-elementatordefault-log", TakeLog());
        Outcome("b2-ord-thenby-where-first", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Where(v => v > 1).First())); Value("b2-ord-thenby-where-first-log", TakeLog());
        // Count and Any of an ordering with ThenBy: the count of the source, no key is computed.
        Outcome("b2-ord-thenby-count", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Count())); Value("b2-ord-thenby-count-log", TakeLog());
        Outcome("b2-ord-thenby-any", () => Show(a.OrderBy(x => T("ok", x % 3)).ThenByDescending(x => T("tk", x)).Any())); Value("b2-ord-thenby-any-log", TakeLog());
        Outcome("b2-ord-thenby-any-empty", () => Show(new int[0].OrderBy(x => x).ThenBy(x => x).Any()));
        Outcome("b2-ord-3keys-count", () => Show(a.OrderBy(x => x % 2).ThenBy(x => x % 3).ThenBy(x => x).Count()));
    }
}

internal sealed class SplitSourceB2 : IEnumerable<int>
{
    private readonly int[] items;
    internal SplitSourceB2(params int[] items) { this.items = items; }
    // The public pattern method and the interface implementation are different sequences: only the interface one is what LINQ reads.
    public IEnumerator<int> GetEnumerator() { FamilyLog.Log.Add("pattern"); return ((IEnumerable<int>)new[] { 100, 200 }).GetEnumerator(); }
    IEnumerator<int> IEnumerable<int>.GetEnumerator() { FamilyLog.Log.Add("iface"); return ((IEnumerable<int>)items).GetEnumerator(); }
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<int>)this).GetEnumerator();
}

internal readonly struct SplitStructB2 : IEnumerable<int>
{
    private readonly int[] items;
    internal SplitStructB2(params int[] items) { this.items = items; }
    public IEnumerator<int> GetEnumerator() { FamilyLog.Log.Add("pattern"); return ((IEnumerable<int>)new[] { 100, 200 }).GetEnumerator(); }
    IEnumerator<int> IEnumerable<int>.GetEnumerator() { FamilyLog.Log.Add("iface"); return ((IEnumerable<int>)items).GetEnumerator(); }
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<int>)this).GetEnumerator();
}

internal sealed class ConvB2
{
    internal static int Calls;
    private readonly int value;
    internal ConvB2(int value) { this.value = value; }
    public static implicit operator int(ConvB2 c) { Calls++; return c.value; }
}

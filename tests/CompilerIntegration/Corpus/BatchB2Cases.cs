#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 2: sources whose public GetEnumerator is not the IEnumerable<T> implementation (the BCL enumerates the interface), and locals that need a user-defined implicit conversion (the BCL converts when its own call is reached).
internal static partial class Program
{
    static void BatchB2()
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

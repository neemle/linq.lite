using System;
using System.Linq;
internal static partial class Program
{
    static partial void Extra();
    static void Main()
    {
        int[] values = { 1, 11, 51, 101 };
        Console.WriteLine("strict-any:" + values.Any());
        Console.WriteLine("strict-count:" + values.Count());
        Console.WriteLine("strict-todictionary:" + values.ToDictionary(x => x, x => x * 2).Count);
        System.Collections.Generic.IEqualityComparer<int> strictComparer = System.Collections.Generic.EqualityComparer<int>.Default;
        Console.WriteLine("strict-todictionary-list:" + new System.Collections.Generic.List<int>(values).ToDictionary(x => x, strictComparer).Count);
        Console.WriteLine("strict-join:" + string.Join(",", values.Join(values, x => x % 10, y => y % 10, (x, y) => x + y).ToArray()));
        Console.WriteLine("strict-leftjoin:" + string.Join(",", values.LeftJoin(new[] { 1 }, x => x, y => y, (x, y) => x + y).ToArray()));
        Console.WriteLine("strict-groupjoin:" + string.Join(",", values.GroupJoin(values, x => x % 10, y => y % 10, (x, ys) => x).ToArray()));
        Console.WriteLine("strict-groupby:" + string.Join(",", values.GroupBy(x => x % 10, x => x * 2).Select(g => g.Key + ":" + string.Join("+", g)).ToArray()));
        Console.WriteLine("strict-join-count:" + values.Join(values, x => x % 10, y => y % 10, (x, y) => x + y).Count());
        Console.WriteLine("strict-join-first:" + values.Join(values, x => x % 10, y => y % 10, (x, y) => x + y).First());
        Console.WriteLine("strict-groupby-count:" + values.GroupBy(x => x % 10).Count());
        Console.WriteLine("strict-aggregate:" + values.Where(x => x > 1).Aggregate((s, x) => s + x));
        Console.WriteLine("strict-orderby-first:" + values.OrderBy(x => x % 7).First());
        Console.WriteLine("strict-orderby-sum:" + values.OrderBy(x => x % 7).Sum(x => x));
        ConcatCastRows(values);
        ConcatCastFailures(values);
        Extra();
        for (int i = 0; i < 1000; i++) Probe(values);
        long before = GC.GetAllocatedBytesForCurrentThread();
        int total = 0;
        for (int i = 0; i < 10000; i++) if (Probe(values)) total++;
        Console.WriteLine("probe-result:" + total);
        Console.WriteLine("allocation:" + (GC.GetAllocatedBytesForCurrentThread() - before));
    }
    static void ConcatCastRows(int[] values)
    {
        object valid = new int[] { 5, 6 };
        Console.WriteLine("strict-concat-cast-count:" + values.Concat(values).Concat((int[])valid).Count());
        Console.WriteLine("strict-concat-cast-last:" + values.Concat(values).Concat((int[])valid).Last());
        Console.WriteLine("strict-concat-as-count:" + values.Concat(values).Concat(valid as int[]).Count());
    }

    static string Caught(Func<object> run)
    {
        try { return run().ToString()!; }
        catch (Exception exception) { return Named(exception); }
    }

    static string Named(Exception exception) => exception switch
    {
        InvalidCastException => "InvalidCastException",
        ArgumentNullException argument => "ArgumentNullException:" + argument.ParamName,
        _ => "Exception",
    };

    static void Print(string name, Func<object> run) =>
        Console.WriteLine("strict-concat-cast-" + name + ":" + Caught(run));

    static void ConcatCastFailures(int[] values)
    {
        object text = "text";
        int[] none = null!;
        int[] noSecond = null!;
        object missing = null!;
        Print("invalid", () => values.Concat(values).Concat((int[])text).Count());
        Print("first", () => none.Concat(values).Concat((int[])text).Count());
        Print("second", () => values.Concat(noSecond).Concat((int[])text).Count());
        Print("null", () => values.Concat(values).Concat((int[])missing).Count());
    }

    static bool Probe(int[] values) => values.Where(x => x > 10).Select(x => x * 2).Any(x => x > 100);
}

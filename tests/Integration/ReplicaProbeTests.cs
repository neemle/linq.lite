using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReplicaProbeTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;

        var source = new object[20];
        for (var i = 0; i < source.Length; i++) source[i] = i % 3 == 0 ? "a" : "bb";
        Func<object, bool> p = x => ((string)x).Length > 1;
        Func<object, object> g = x => x;
        for (var n = 0; n < 500; n++) Hand.Run<object, object>(source, p, g);
        M.Events.Clear();
        for (var pass = 0; pass < 30; pass++)
        {
            M.Pass = pass;
            for (var n = 0; n < 2000; n++)
            {
                M.N = n;
                M.Start();
                Hand.Run<object, object>(source, p, g);
                M.At(99);
            }
        }

        foreach (var line in M.Events) Console.WriteLine(line);

        static class M
        {
            public static long Last;
            public static int Pass;
            public static int N;
            public static readonly List<string> Events = new();

            public static void Start() => Last = GC.GetAllocatedBytesForCurrentThread();

            public static void At(int id)
            {
                var now = GC.GetAllocatedBytesForCurrentThread();
                var delta = now - Last;
                if (delta >= 4096 && Events.Count < 80)
                {
                    Events.Add("alloc site " + id + " pass " + Pass + " call " + N + " bytes " + delta);
                }

                Last = GC.GetAllocatedBytesForCurrentThread();
            }
        }

        static class Hand
        {
            public static List<T1> Run<T0, T1>(T0[] a, Func<T0, bool> p, Func<T0, T1> g) =>
                Ix.ToList2(Ix.Select1(Ix.Where0(a, p), g));
        }

        sealed class Prefix<T0> : IEnumerable<T0>
        {
            [ThreadStatic]
            internal static Prefix<T0>? t_free;
            internal T0[]? _source;
            internal Func<T0, bool>? _where0;

            IEnumerator<T0> IEnumerable<T0>.GetEnumerator() => throw new NotSupportedException();

            IEnumerator IEnumerable.GetEnumerator() => throw new NotSupportedException();
        }

        interface IFusedToList<T1>
        {
            List<T1> ToList();
        }

        sealed class Carrier<T0, T1> : IEnumerable<T1>, IFusedToList<T1>
        {
            [ThreadStatic]
            internal static Carrier<T0, T1>? t_free;
            internal T0[]? _source;
            internal Func<T0, bool>? _where0;
            internal Func<T0, T1>? _select1;

            IEnumerator<T1> IEnumerable<T1>.GetEnumerator() => throw new NotSupportedException();

            IEnumerator IEnumerable.GetEnumerator() => throw new NotSupportedException();

            public List<T1> ToList()
            {
                Carrier<T0, T1> chain = this;
                T0[] items = chain._source!;
                Func<T0, bool> where0 = chain._where0!;
                Func<T0, T1> select1 = chain._select1!;
                chain._source = null;
                chain._where0 = null;
                chain._select1 = null;
                Carrier<T0, T1>.t_free = chain;
                M.At(30);
                var buffer = System.Buffers.ArrayPool<T1>.Shared.Rent(items.Length);
                M.At(31);
                var count = 0;
                try
                {
                    foreach (T0 item in items)
                    {
                        if (!where0(item))
                        {
                            continue;
                        }

                        T1 value1 = select1(item);
                        buffer[count] = value1;
                        count++;
                    }

                    M.At(32);
                    List<T1> toList = new List<T1>(count);
                    M.At(33);
                    System.Runtime.InteropServices.CollectionsMarshal.SetCount(toList, count);
                    M.At(34);
                    new ReadOnlySpan<T1>(buffer, 0, count).CopyTo(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(toList));
                    M.At(35);
                    return toList;
                }
                finally
                {
                    System.Buffers.ArrayPool<T1>.Shared.Return(buffer, System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T1>());
                    M.At(36);
                }
            }
        }

        static class Ix
        {
            public static IEnumerable<T0> Where0<T0>(IEnumerable<T0> source, Func<T0, bool> predicate)
            {
                ArgumentNullException.ThrowIfNull(source);
                M.At(1);
                ArgumentNullException.ThrowIfNull(predicate);
                M.At(2);
                Prefix<T0> chain = Prefix<T0>.t_free ?? new Prefix<T0>();
                M.At(3);
                Prefix<T0>.t_free = null;
                M.At(4);
                chain._source = (T0[])source;
                M.At(5);
                chain._where0 = predicate;
                M.At(6);
                return chain;
            }

            public static IEnumerable<T1> Select1<T0, T1>(IEnumerable<T0> source, Func<T0, T1> selector)
            {
                Prefix<T0> prefix = (Prefix<T0>)source;
                M.At(10);
                if (selector == null)
                {
                    throw new ArgumentNullException("selector");
                }

                M.At(11);
                Carrier<T0, T1> chain = Carrier<T0, T1>.t_free ?? new Carrier<T0, T1>();
                M.At(12);
                Carrier<T0, T1>.t_free = null;
                M.At(13);
                chain._source = prefix._source;
                chain._where0 = prefix._where0;
                chain._select1 = selector;
                M.At(14);
                prefix._source = null;
                prefix._where0 = null;
                Prefix<T0>.t_free = prefix;
                M.At(15);
                return chain;
            }

            public static List<T1> ToList2<T1>(IEnumerable<T1> source)
            {
                var fused = (IFusedToList<T1>)source;
                M.At(20);
                var result = fused.ToList();
                M.At(21);
                return result;
            }
        }
        """;

    public static TheoryData<int, string> Runs
    {
        get
        {
            var data = new TheoryData<int, string>();
            foreach (var variant in new[] { "marks", "plain", "file" })
            {
                for (var run = 0; run < 100; run++)
                {
                    data.Add(run, variant);
                }
            }

            return data;
        }
    }

    private static string Variant(string variant)
    {
        if (variant == "marks")
        {
            return Program;
        }

        var lines = Program.Split('\n').Where(line => !line.Contains("M.At(", StringComparison.Ordinal) || line.Contains("M.At(99)", StringComparison.Ordinal));
        var text = string.Join('\n', lines);
        if (variant == "file")
        {
            foreach (var kind in new[] { "sealed class Prefix<", "interface IFusedToList<", "sealed class Carrier<", "static class Ix", "static class Hand" })
            {
                text = text.Replace("\n" + kind, "\nfile " + kind, StringComparison.Ordinal);
            }
        }

        return text;
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void NoStatementOfTheHandWrittenReplicaTakesAnAllocationEvent(int run, string variant)
    {
        var result = Harness.Run(Variant(variant));

        Assert.Null(result.Failure);
        Assert.False(result.Output.Contains("alloc", StringComparison.Ordinal), "REPLICA " + variant + " run " + run + "\n" + result.Output);
    }
}

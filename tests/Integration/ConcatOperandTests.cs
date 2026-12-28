using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConcatOperandTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        int[] values = [4, 1, 3];
        Func<IEnumerable<int>>[] operands =
        [
            () => values, () => new List<int>(values), () => new Own(values), () => new HashSet<int>(values),
            () => new Queue<int>(values), () => Enumerable.Range(5, 3), () => values.OrderBy(H.Seen),
            () => values.Select(H.Seen), () => values.Where(x => H.Seen(x) > 1), () => values.Take(2),
            () => H.Walk(values), () => H.Walk([]), () => Array.Empty<int>(), () => new List<int>(),
            () => values.Concat(H.Walk([7])), () => new[] { int.MaxValue, 1 }.Select(H.Seen), () => null!,
        ];
        int[][] roots = [[1, 2, 5], []];
        for (var at = 0; at < operands.Length * roots.Length; at++)
        {
            var operand = operands[at / roots.Length];
            var a = roots[at % roots.Length];
            List<int> l = [.. a], o = new Own(a);
            H.Write(at + " array", () => a.Concat(operand()).Count(), () => a.Concat(operand()).Sum(),
                () => a.Concat(operand()).ToList());
            H.Write(at + " list", () => l.Concat(operand()).Count(), () => l.Concat(operand()).Sum(),
                () => l.Concat(operand()).ToList());
            H.Write(at + " own", () => o.Concat(operand()).Count(), () => o.Concat(operand()).Sum(),
                () => o.Concat(operand()).ToList());
        }

        string[] words = ["a", "b"];
        Console.WriteLine(new object[] { 1 }.Concat(words).ToList().Count);
        Console.WriteLine(new object[] { 1 }.Concat(new string[0]).ToList().Capacity);

        class Own(IEnumerable<int> values) : List<int>(values), ICollection<int>, IEnumerable<int>
        {
            int ICollection<int>.Count => H.Seen(base.Count);

            void ICollection<int>.CopyTo(int[] array, int index)
            {
                H.Seen(index);
                CopyTo(array, index);
            }

            IEnumerator<int> IEnumerable<int>.GetEnumerator() => H.Walk([.. this]).GetEnumerator();
        }

        static class H
        {
            public static int Seen(int x)
            {
                Console.Write(x + " ");
                return x;
            }

            public static IEnumerable<int> Walk(int[] values)
            {
                Console.Write("< ");
                try { foreach (var value in values) yield return value; }
                finally { Console.Write("> "); }
            }

            public static void Write(string label, Func<int> count, Func<int> sum, Func<List<int>> list)
            {
                Try(label + " count", () => count().ToString());
                Try(label + " sum", () => sum().ToString());
                Try(label + " list", () => { var all = list(); return string.Join(",", all) + "#" + all.Capacity; });
            }

            private static void Try(string label, Func<string> go)
            {
                Console.Write(label + ": ");
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + (e as ArgumentException)?.ParamName); }
            }
        }
        """;

    [Fact]
    public void AnOperandOfAnyTypeIsCountedCopiedAndWalkedAsSystemLinqDoes()
    {
        var result = Parity.Intercepted(Program);

        Assert.Null(result.Failure);
        Assert.Equal((9 + 2) * 2, Parity.InterceptorCount(result));
    }
}

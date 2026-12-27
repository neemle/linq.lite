using Xunit;

namespace LinqLite.Integration.Tests;

// Added values or an operand behind a Select at a generic site, over every root whose count System.Linq knows: the
// list has the Capacity System.Linq gives it.
public sealed class GrownListCapacityTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var count in new[] { 0, 1, 5, 1000 })
        {
            G.Show(count, x => x * 2, -1, new[] { 7, 8, 9 });
            G.Show(count, x => "" + x, "t", new[] { "u" });
        }

        static class G
        {
            public static void Show<T>(int count, Func<int, T> convert, T tail, T[] more)
            {
                var others = new List<T>(more);
                var data = Enumerable.Range(0, count).ToArray();
                var list = new List<int>(data);
                Write(Enumerable.Range(0, count).Select(convert).Append(tail).ToList());
                Write(Enumerable.Range(0, count).Select(convert).Prepend(tail).ToList());
                Write(Enumerable.Range(0, count).Select(convert).Append(tail).Append(tail).ToList());
                Write(Enumerable.Range(0, count).Select(convert).Prepend(tail).Prepend(tail).ToList());
                Write(Enumerable.Range(0, count).Select(convert).Prepend(tail).Append(tail).ToList());
                Write(Enumerable.Range(0, count).Select(convert).Select(x => x).Append(tail).ToList());
                Write(Enumerable.Range(0, count).Select(convert).Concat(more).ToList());
                Write(Enumerable.Range(0, count).Select(convert).Concat(others).ToList());
                Write(Enumerable.Repeat(3, count).Select(convert).Append(tail).ToList());
                Write(Enumerable.Repeat(3, count).Select(convert).Prepend(tail).ToList());
                Write(Enumerable.Repeat(3, count).Select(convert).Concat(more).ToList());
                Write(Enumerable.Repeat(tail, count).Append(tail).ToList());
                Write(Enumerable.Repeat(tail, count).Prepend(tail).ToList());
                Write(data.Select(convert).Append(tail).ToList());
                Write(data.Select(convert).Concat(more).ToList());
                Write(data.Select(convert).Concat(others).ToList());
                Write(list.Select(convert).Prepend(tail).ToList());
                Write(list.Select(convert).Concat(more).ToList());
            }

            private static void Write<T>(List<T> values) => Console.WriteLine(values.Count + " of " + values.Capacity
                + (values.Count > 0 ? " " + values[0] + " " + values[values.Count - 1] : ""));
        }
        """;

    [Fact]
    public void TheListHasTheCapacityOfSystemLinq() => Parity.Intercepted(
        Program,
        left:
        [
            .. Enumerable.Repeat("Select.Concat.ToList LinkOutsideUnitTable", 6),
            "Select.Append.Append.ToList LinkOutsideUnitTable",
            "Select.Prepend.Append.ToList LinkOutsideUnitTable",
            "Select.Prepend.Prepend.ToList LinkOutsideUnitTable",
        ]);
}

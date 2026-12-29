using Xunit;

namespace LinqLite.Integration.Tests;

// A generic chain split behind a Select: the later part reads the part under it, which has no length to size a list
// by. It compiles and gives the elements and the Capacity of System.Linq, over data with and without elements.
public sealed class SplitChainCapacityTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var trace = new System.Text.StringBuilder();
        foreach (var data in new[] { new int[0], new[] { 7 }, new[] { 1, 2, 3, 4, 5 } })
        foreach (var footer in new[] { new string[0], new[] { "x", "y" } })
        {
            trace.Clear();
            G.Show(data, x => { trace.Append(x); return "" + x; }, footer, "end");
            G.Show(data.Select(x => "" + x).ToArray(), x => { trace.Append(x); return x; }, footer, "end");
            Console.WriteLine(trace);
        }

        static class G
        {
            public static void Show<T>(T[] data, Func<T, string> format, string[] footer, string last)
            {
                var list = new List<T>(data);
                var tail = new List<string>(footer);
                Write(data.Select(format).Select((s, i) => i + s).Append(last).ToList());
                Write(data.Select(format).Select((s, i) => i + s).Prepend(last).ToList());
                Write(data.Select(format).Select((s, i) => i + s).Append(last).Append(last).ToList());
                Write(data.Select(format).Select((s, i) => i + s).Concat(footer).ToList());
                Write(data.Select(format).Select((s, i) => i + s).Concat(tail).ToList());
                Write(data.Select(format).Select((s, i) => i + s).Concat(footer).Append(last).ToList());
                Write(data.Select(format).Where((s, i) => i % 2 == 0).Append(last).ToList());
                Write(data.Select(format).Where((s, i) => i % 2 == 0).Concat(footer).ToList());
                Write(list.Select(format).Select((s, i) => i + s).Append(last).ToList());
                Write(list.Select(format).Select((s, i) => i + s).Concat(footer).ToList());
                Write(data.Select(format).Select((s, i) => i + s).Append(last).ToArray());
                Write(data.Select(format).Select((s, i) => i + s).Concat(footer).ToArray());
            }

            private static void Write(List<string> values) =>
                Console.WriteLine(string.Join(",", values) + " of " + values.Capacity);

            private static void Write(string[] values) => Console.WriteLine(string.Join(",", values));
        }
        """;

    [Fact]
    public void TheElementsAndTheCapacityAreThoseOfSystemLinq() => Parity.Intercepted(
        Program,
        left:
        [
            "Select.Select.Append.Append.ToList LinkOutsideUnitTable",
            "Select.Select.Concat.Append.ToList LinkOutsideUnitTable",
        ]);
}

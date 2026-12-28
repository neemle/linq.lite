using Xunit;

namespace LinqLite.Integration.Tests;

// Over an empty array System.Linq counts what was added cheaply, a Select behind it too: the list is made with that
// room, and a Last behind a Take selects nothing (LINQ-633).
public sealed class EmptyStartSelectedTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var root in new[] { new int[0], new[] { 5 } })
        {
            Listed(() => root.Where(x => x > 0).Append(1).Select(Sel).Append(2).ToList());
            Listed(() => root.Where(x => x > 0).Prepend(1).Select(Sel).Append(2).ToList());
            Listed(() => root.Where(x => x > 0).Append(1).Append(3).Select(Sel).ToList());
            Row(() => root.Where(x => x > 0).Append(1).Select(Sel).Append(2).Take(3).Last());
            Row(() => root.Where(x => x > 0).Append(1).Select(Sel).Append(2).Take(3).LastOrDefault());
            Row(() => root.Where(x => x > 0).Append(1).Append(3).Select(Sel).Append(2).Take(2).Last());
            Row(() => root.Where(x => x > 0).Append(1).Select(Sel).Append(2).Last());
        }

        static int Sel(int x) { Console.Write("s" + x); return x; }
        static void Row(Func<int> run) => Console.WriteLine(" " + run());
        static void Listed(Func<List<int>> run)
        {
            var made = run();
            Console.WriteLine(" " + string.Join(",", made) + " " + made.Capacity);
        }
        """;

    [Fact]
    public void WhatIsAddedToNothingIsCountedAndTakenAsBySystemLinq() => Parity.Intercepted(Program);
}

using Xunit;

namespace LinqLite.Integration.Tests;

// Size-optimised: a place behind a Select over cut Range or Repeat bounds is read by index (LINQ-633).
public sealed class SizeOptPlaceTests
{
    private const string Placed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on) && on);
        Console.WriteLine(Enumerable.Range(0, 100).Select(Sel).Take(5).ElementAt(2));
        Console.WriteLine(Enumerable.Range(0, 100).Select(Sel).Take(5).Last());
        Console.WriteLine(Enumerable.Range(0, 100).Select(Sel).Take(5).LastOrDefault());
        Console.WriteLine(Enumerable.Range(0, 100).Select(Sel).Take(5).ElementAtOrDefault(7));
        Console.WriteLine(Enumerable.Repeat(7, 100).Select(Sel).Take(5).ElementAt(2));
        static int Sel(int x) { Console.Write("s" + x); return x; }
        """;

    [Fact]
    public void APlaceBehindASelectOverCutBoundsIsNotWalkedTo()
    {
        SizeOptHost.AssertSame(Placed);

        Assert.All(Harness.Generate([Placed]).Sources, text =>
            Assert.DoesNotContain("for (int position", text, StringComparison.Ordinal));
    }
}

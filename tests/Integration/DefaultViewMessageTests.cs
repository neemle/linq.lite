using Xunit;

namespace LinqLite.Integration.Tests;

// A default ArraySegment or ImmutableArray refuses to be enumerated with its own message (LINQ-567).
public sealed class DefaultViewMessageTests
{
    private const string Program = """
        using System;
        using System.Collections.Immutable;
        using System.Linq;

        var calls = 0;
        Func<int, bool> p = x => { calls++; return true; };
        Func<int, int, bool> w = (x, i) => { calls++; return true; };
        Func<int, int, int> s = (x, i) => { calls++; return x; };
        var segment = default(ArraySegment<int>);
        var immutable = default(ImmutableArray<int>);

        Run("segment first", () => segment.First(p));
        Run("segment first or default", () => segment.FirstOrDefault(p));
        Run("segment single", () => segment.Single(p));
        Run("segment single or default", () => segment.SingleOrDefault(p));
        Run("segment where count", () => segment.Where(p).Count());
        Run("segment indexed where array", () => segment.Where(w).ToArray().Length);
        Run("segment indexed select list", () => segment.Select(s).ToList().Count);
        Run("segment select sum", () => segment.Select(x => x + 1).Sum());
        Run("segment long count", () => segment.LongCount());
        Run("immutable sum", () => immutable.Sum());
        Run("immutable where first", () => immutable.Where(w).First());
        Run("immutable select first", () => immutable.Select(s).First(p));
        Run("immutable select last", () => immutable.Select(s).Last());
        Run("immutable select single or default", () => immutable.Select(s).SingleOrDefault());
        Run("immutable select element", () => immutable.Select(s).ElementAt(0));
        Run("immutable select element or default", () => immutable.Select(s).ElementAtOrDefault(1));

        void Run<R>(string label, Func<R> go)
        {
            calls = 0;
            try { Console.WriteLine(label + " = " + go()); }
            catch (Exception e)
            {
                Console.WriteLine(label + " = " + e.GetType().FullName + " | " + calls + " | " + e.Message);
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADefaultViewRaisesTheExceptionOfSystemLinqWithItsMessageInBothResourceModes(bool resourceKeys)
    {
        var mode = "-p:UseSystemResourceKeys=" + resourceKeys;

        var classic = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.Contains(generated.GeneratedFiles, text => text.Contains(".GetEnumerator()", StringComparison.Ordinal)
            && text.Contains("new InvalidOperationException()", StringComparison.Ordinal));
        Assert.Equal(classic.Output, generated.Output);
        Assert.Contains("System.InvalidOperationException | 0 |", generated.Output, StringComparison.Ordinal);
    }
}

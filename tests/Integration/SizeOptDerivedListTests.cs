// A source whose written type derives from List<T> is never exactly a List<T>: compact mode leaves it to System.Linq.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SizeOptDerivedListTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on) && on);
        var marked = new Marked([3, 1, 4, 1, 5]);
        Marked none = null!;
        var calls = 0;
        Func<int, bool> big = x => { calls++; return x > 2; };
        Console.WriteLine(marked.Where(big).Count());
        Console.WriteLine(marked.Where(big).Select(x => x * 2).Sum());
        Console.WriteLine(marked.Where(big).First());
        Console.WriteLine(string.Join(",", marked.Select(x => x + 1).ToList()));
        Console.WriteLine(string.Join(",", marked.Skip(1).Take(2).ToArray()));
        Console.WriteLine(new List<int> { 1, 5, 9 }.Where(big).Count());
        Console.WriteLine(calls);
        Refused(() => none.Where(big).Count());
        Refused(() => marked.Where((Func<int, bool>)null!).Count());
        Refused(() => marked.Where(x => x > 0 ? throw new InvalidOperationException("lambda") : false).Count());

        static void Refused(Func<int> call)
        {
            try
            {
                Console.WriteLine(call());
            }
            catch (Exception error)
            {
                Console.WriteLine(error.GetType().Name + " " + (error as ArgumentException)?.ParamName);
            }
        }

        sealed class Marked(IEnumerable<int> items) : List<int>(items);
        """;

    [Fact]
    public void ADerivedListAnswersAsTheSizeOptimisedSystemLinqDoes() => SizeOptHost.AssertSame(Program);

    [Fact]
    public void OnlyTheSiteWhoseSourceMayBeAListAsksForItsTypeAtRunTime()
    {
        var generated = Harness.Generate([Program]);

        var asking = generated.Sources.Count(source => source.Contains(
            ".GetType() != typeof(global::System.Collections.Generic.List<int>)", StringComparison.Ordinal));

        Assert.Equal(1, asking);
    }
}

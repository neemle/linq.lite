using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementAtFirstChanceTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var raised = 0;
        var probing = Environment.CurrentManagedThreadId;
        void Count(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
        {
            if (Environment.CurrentManagedThreadId == probing) raised++;
        }

        var empty = Array.Empty<int>();
        var some = new[] { 1, 2, 3 };
        AppDomain.CurrentDomain.FirstChanceException += Count;
        try
        {
            Probe("where", () => empty.Where(x => x > 0).ElementAt(1));
            Probe("select", () => empty.Select(x => x + 1).ElementAt(1));
            Probe("select-where", () => empty.Select(x => x + 1).Where(x => x > 0).ElementAt(1));
            Probe("negative", () => empty.Where(x => x > 0).ElementAt(-1));
            Probe("generic where", () => G.Where(empty, x => x > 0, 1));
            Probe("generic select-where", () => G.SelectWhere(empty, x => x, x => x > 0, 1));
            Probe("generic select-select", () => G.SelectSelect(empty, x => x, 1));
            Probe("past the end", () => some.Where(x => x > 1).ElementAt(5));
            Probe("list", () => new List<int>().Where(x => x > 0).ElementAt(1));
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= Count;
        }

        void Probe(string name, Func<int> call)
        {
            for (var round = 0; round < 3; round++)
            {
                raised = 0;
                try { call(); }
                catch (ArgumentOutOfRangeException e)
                {
                    Console.WriteLine(name + " " + raised + " " + e.ParamName + " " + e.Message);
                }
            }
        }

        static class G
        {
            public static T Where<T>(T[] a, Func<T, bool> p, int index) => a.Where(p).ElementAt(index);

            public static T SelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p, int index) =>
                a.Select(f).Where(p).ElementAt(index);

            public static T SelectSelect<T>(T[] a, Func<T, T> f, int index) => a.Select(f).Select(f).ElementAt(index);
        }
        """;

    [Fact]
    public void AnEmptyArrayRaisesTheSameNumberOfExceptionsAndTheSameMessageAsSystemLinq()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal(classic.Output, generated.Output);
        Assert.Contains("where 1 index", generated.Output, StringComparison.Ordinal);
        Assert.Contains("generic select-where 1 index", generated.Output, StringComparison.Ordinal);
    }
}

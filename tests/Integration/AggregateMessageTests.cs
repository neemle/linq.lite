using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregateMessageTests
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
        var list = new List<int>(some);
        AppDomain.CurrentDomain.FirstChanceException += Count;
        try
        {
            Probe("where", () => some.Where(x => x > 9).Aggregate((t, x) => t + x));
            Probe("select where", () => list.Select(x => x + 1).Where(x => x > 9).Aggregate((t, x) => t + x));
            Probe("select empty", () => empty.Select(x => x + 1).Aggregate((t, x) => t + x));
            Probe("empty array where", () => empty.Where(x => x > 0).Aggregate((t, x) => t + x));
            Probe("empty array select where", () => empty.Select(x => x).Where(x => x > 0).Aggregate((t, x) => t));
            Probe("empty list", () => new List<int>().Where(x => x > 0).Aggregate((t, x) => t + x));
            Probe("generic where", () => G.Where(some));
            Probe("generic where empty", () => G.Where(empty));
            Probe("generic select", () => G.Select(some, x => x + 1));
            Probe("generic select empty", () => G.Select(empty, x => x + 1));
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= Count;
        }

        void Probe(string name, Func<int> call)
        {
            foreach (var culture in new[] { "", "de-DE", "ja-JP", "uk-UA" })
            {
                System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(culture);
                for (var round = 0; round < 3; round++)
                {
                    raised = 0;
                    try { call(); }
                    catch (InvalidOperationException e)
                    {
                        var type = e.GetType().FullName;
                        Console.WriteLine(name + " " + culture + "|" + raised + "|" + type + "|" + e.Message);
                    }
                }
            }
        }

        static class G
        {
            public static int Where<T>(T[] a) => a.Where(x => false).Aggregate((t, x) => t)!.GetHashCode();

            public static int Select<T>(T[] a, Func<T, int> f) =>
                a.Select(f).Where(x => x > 9).Aggregate((t, x) => t + x);
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnUnseededFoldOfNothingRaisesOneFirstChanceExceptionAndTheMessageOfSystemLinqInBothModes(
        bool resourceKeys)
    {
        var mode = "-p:UseSystemResourceKeys=" + (resourceKeys ? "true" : "false");

        var classic = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=true");

        TestContext.Current.TestOutputHelper?.WriteLine(classic.BuildLog + classic.Output);
        Assert.Equal(0, classic.ExitCode);
        TestContext.Current.TestOutputHelper?.WriteLine(generated.BuildLog + generated.Output);
        Assert.Equal(0, generated.ExitCode);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
        var rows = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(row => row.Split('|'))
            .ToList();
        Assert.NotEmpty(rows);
        Assert.Equal(0, rows.Count(row => row[1] != "1"));
        Assert.Equal(0, rows.Count(row => row[3].Contains(' ', StringComparison.Ordinal) == resourceKeys));
    }
}

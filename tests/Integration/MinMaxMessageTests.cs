using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxMessageTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine("runtime " + Environment.Version.Major);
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
            Probe("min where", () => some.Where(x => x > 9).Min());
            Probe("max where", () => some.Where(x => x > 9).Max());
            Probe("min select where", () => list.Select(x => x + 1).Where(x => x > 9).Min());
            Probe("max select", () => empty.Select(x => x + 1).Max());
            Probe("min empty array where", () => empty.Where(x => x > 0).Min());
            Probe("max empty array select where", () => empty.Select(x => x + 1).Where(x => x > 0).Max());
            Probe("min empty list", () => new List<int>().Where(x => x > 0).Min());
            Probe("generic min", () => G.Min(some, x => x + 1));
            Probe("generic max where", () => G.MaxWhere(some, x => x + 1));
            Probe("generic max empty", () => G.MaxWhere(empty, x => x + 1));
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
            public static int Min<T>(T[] a, Func<T, int> f) => a.Select(f).Where(x => x > 9).Min();

            public static int MaxWhere<T>(T[] a, Func<T, int> f) => a.Select(f).Where(x => x > 9).Max();
        }
        """;

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AnEmptyResultRaisesOneFirstChanceExceptionOnEveryRaiseAndTheMessageOfSystemLinqInBothModes(
        bool resourceKeys,
        bool builtForNet10)
    {
        var mode = "-p:UseSystemResourceKeys=" + (resourceKeys ? "true" : "false");
        string[] framework = builtForNet10 ? ["-p:ConsumerFramework=net10.0", "-p:RollForward=LatestMajor"] : [];

        var classic = ConsumerBuild.Run(Program, [mode, .. framework, "-p:LinqLiteEnabled=false"]);
        var generated = ConsumerBuild.Run(Program, [mode, .. framework, "-p:LinqLiteEnabled=true"]);

        TestContext.Current.TestOutputHelper?.WriteLine(classic.BuildLog + classic.Output);
        Assert.Equal(0, classic.ExitCode);
        TestContext.Current.TestOutputHelper?.WriteLine(generated.BuildLog + generated.Output);
        Assert.Equal(0, generated.ExitCode);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var runtime = int.Parse(lines[0].Split(' ')[1], CultureInfo.InvariantCulture);
        Assert.InRange(runtime, Environment.Version.Major, int.MaxValue);
        var rows = lines.Skip(1).Select(row => row.Split('|')).ToList();
        Assert.NotEmpty(rows);
        Assert.Equal(0, rows.Count(row => row[1] != "1"));
        Assert.Equal(0, rows.Count(row => row[3].Contains(' ', StringComparison.Ordinal) == resourceKeys));
    }
}

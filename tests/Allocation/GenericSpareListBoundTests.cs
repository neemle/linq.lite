using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericSpareListBoundTests
{
    private const double Tolerance = 1.10;

    private const double SlackNanoseconds = 3;

    private const int Types = 256;

    private const int Alternated = 12;

    private static readonly string[] Properties =
        ["-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false"];

    private static readonly Lazy<Measured> Rows = new(Measure);

    private const string Support = """
        static class Cost
        {
            public static void Time(string name, Action call)
            {
                for (var warm = 0; warm < 2000; warm++) call();
                var least = double.MaxValue;
                for (var round = 0; round < 25; round++)
                {
                    var start = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (var index = 0; index < 1000; index++) call();
                    var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalNanoseconds / 1000;
                    if (elapsed < least) least = elapsed;
                }

                Console.WriteLine(name + "|" + least.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            }

            public static void Bytes(string name, Action[] alternate)
            {
                for (var warm = 0; warm < 200; warm++) foreach (var call in alternate) call();
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var round = 0; round < 1000; round++) foreach (var call in alternate) call();
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Console.WriteLine(name + "|" + (bytes / (1000 * alternate.Length)));
            }
        }

        static class Many
        {
            public static U Run<T, U>(T[] a, Func<T, T> f, Func<T, U> g) =>
                a.Select(f).Select(g).ElementAtOrDefault(0)!;
        }

        static class Alternate
        {
            public static U Run<T, U>(T[] a, Func<T, T> f, Func<T, U> g) =>
                a.Select(f).Select(g).ElementAtOrDefault(0)!;
        }
        """;

    private sealed record Measured(
        Dictionary<string, double> Generated,
        Dictionary<string, double> Classic,
        ConsumerResult Last);

    [Fact]
    public void AfterTwoHundredAndFiftySixResultTypesTheFirstTypeIsNoSlowerThanSystemLinq()
    {
        var measured = Rows.Value;

        var over = measured.Classic.Where(row => row.Key.StartsWith("time", StringComparison.Ordinal))
            .Where(row => measured.Generated[row.Key] > row.Value * Tolerance + SlackNanoseconds)
            .Select(row => row.Key + ": " + measured.Generated[row.Key] + " ns against " + row.Value + " ns");
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    [Fact]
    public void TwelveResultTypesAlternatedAtOneLevelAllocateNoMoreBytesPerCallThanSystemLinq()
    {
        var measured = Rows.Value;

        var over = measured.Classic.Where(row => row.Key.StartsWith("bytes", StringComparison.Ordinal))
            .Where(row => measured.Generated[row.Key] > row.Value)
            .Select(row => row.Key + ": " + measured.Generated[row.Key] + " bytes against " + row.Value);
        Assert.Contains(measured.Generated.Keys, key => key.StartsWith("bytes", StringComparison.Ordinal));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static Measured Measure()
    {
        var program = Program();
        var (classic, off) = FreshRuns.Least(
            AllocationConsumer.Run, program, [.. Properties, "-p:LinqLiteEnabled=false"]);
        var (generated, on) = FreshRuns.Least(
            AllocationConsumer.Run, program, [.. Properties, "-p:LinqLiteEnabled=true"]);

        Assert.Empty(off.GeneratedFiles);
        Assert.NotEmpty(on.GeneratedFiles);
        Assert.Equal(classic.Count, generated.Count);
        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(
            Environment.NewLine,
            classic.Select(row => row.Key + ": System.Linq " + row.Value + ", generated " + generated[row.Key])));
        return new Measured(generated, classic, on);
    }

    private static string Program()
    {
        var types = new StringBuilder();
        var warm = new StringBuilder();
        for (var type = 0; type < Types; type++)
        {
            types.Append("sealed class R" + type + " { public static readonly R" + type + " Instance = new(); }\n");
            warm.Append("Many.Run(data, f, " + Selector(type) + ");\n");
        }

        var rows = new StringBuilder();
        rows.Append("Cost.Time(\"time first type before\", () => Many.Run(data, f, " + Selector(0) + "));\n");
        rows.Append(warm);
        rows.Append("Cost.Time(\"time first type after " + Types + "\", () => Many.Run(data, f, "
            + Selector(0) + "));\n");
        rows.Append("Cost.Time(\"time last type after " + Types + "\", () => Many.Run(data, f, "
            + Selector(Types - 1) + "));\n");
        var calls = Enumerable.Range(0, Alternated)
            .Select(type => "() => Alternate.Run(data, f, " + Selector(type) + ")");
        rows.Append("Cost.Bytes(\"bytes " + Alternated + " types\", new Action[] { "
            + string.Join(", ", calls) + " });\n");
        return "using System;\nusing System.Linq;\n\nvar data = new[] { 1 };\nFunc<int, int> f = x => x;\n"
            + rows + "\n" + Support + "\n" + types;
    }

    private static string Selector(int type) => "(Func<int, R" + type + ">)(x => R" + type + ".Instance)";
}

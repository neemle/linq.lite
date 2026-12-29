// The stepped carrier is busy while the fold lambda runs: a call of the same site made there takes another one.
using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NestedFoldBytesTests
{
    private const string Sites = """

        static class Sites
        {
            static T Seeded<T>(T[] a, T seed, Func<T, T> s, Func<T, T, T> f, int depth) =>
                a.Select(s).Aggregate(seed, (t, x) =>
                {
                    if (depth > 0) Seeded(a, seed, s, f, depth - 1);
                    return f(t, x);
                });

            static T SeededLinq<T>(T[] a, T seed, Func<T, T> s, Func<T, T, T> f, int depth) =>
                Enumerable.Aggregate(Enumerable.Select(a, s), seed, (t, x) =>
                {
                    if (depth > 0) SeededLinq(a, seed, s, f, depth - 1);
                    return f(t, x);
                });

            static T Selected<T>(List<T> a, T seed, Func<T, bool> p, Func<T, T> s, Func<T, T, T> f, int depth) =>
                a.Where(p).Select(s).Aggregate(seed, (t, x) =>
                {
                    if (depth > 0) Selected(a, seed, p, s, f, depth - 1);
                    return f(t, x);
                }, t => t);

            static T SelectedLinq<T>(List<T> a, T seed, Func<T, bool> p, Func<T, T> s, Func<T, T, T> f, int depth) =>
                Enumerable.Aggregate(Enumerable.Select(Enumerable.Where(a, p), s), seed, (t, x) =>
                {
                    if (depth > 0) SelectedLinq(a, seed, p, s, f, depth - 1);
                    return f(t, x);
                }, t => t);

            public static void Run()
            {
                Func<int, bool> p = x => x > 1;
                Func<int, int> s = x => x * 2;
                Func<int, int, int> f = (t, x) => t + x;
                var array = new[] { 1, 2, 3 };
                var list = new List<int> { 1, 2, 3 };
                Cost.Row("seeded", () => Seeded(array, 5, s, f, 2), () => SeededLinq(array, 5, s, f, 2));
                Cost.Row("selected", () => Selected(list, 5, p, s, f, 2), () => SelectedLinq(list, 5, p, s, f, 2));
            }
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void ACallOfTheSameSiteInsideTheFoldGivesTheResultAndAtMostTheBytesOfSystemLinq(params string[] properties)
    {
        var source = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nSites.Run();\n\n"
            + NestedCallProgram.Support + "\n" + Sites;

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Contains(result.GeneratedFiles, text => text.Contains("IStepped<", StringComparison.Ordinal));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(["seeded", "selected"], rows.Select(row => row[0]));
        Assert.All(rows, row => Assert.True(row[1] == "True" && Bytes(row[2]) <= Bytes(row[3]), string.Join(' ', row)));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}

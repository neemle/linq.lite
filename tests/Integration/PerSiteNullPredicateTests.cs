using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PerSiteNullPredicateTests
{
    private const int Probes = 36;

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        G.Run(new[] { 1, 2, 3 }, new List<int> { 1, 2, 3 }, x => x, x => x > 1);
        G.Run(new[] { "a", "bb" }, new List<string> { "a", "bb" }, x => x, x => x.Length > 1);

        static class G
        {
            public static void Run<T>(T[] a, List<T> l, Func<T, T> f, Func<T, bool> p)
            {
                Probe("S count", q => a.Select(f).Count(q), p);
                Probe("S any", q => a.Select(f).Any(q) ? 1 : 0, p);
                Probe("S all", q => a.Select(f).All(q) ? 1 : 0, p);
                Probe("WS count", q => a.Where(p).Select(f).Count(q), p);
                Probe("WS any", q => a.Where(p).Select(f).Any(q) ? 1 : 0, p);
                Probe("WS all", q => a.Where(p).Select(f).All(q) ? 1 : 0, p);
                Probe("SS count", q => a.Select(f).Select(f).Count(q), p);
                Probe("SS any", q => a.Select(f).Select(f).Any(q) ? 1 : 0, p);
                Probe("SS all", q => a.Select(f).Select(f).All(q) ? 1 : 0, p);
                Probe("SW count", q => a.Select(f).Where(p).Count(q), p);
                Probe("SW any", q => a.Select(f).Where(p).Any(q) ? 1 : 0, p);
                Probe("SW all", q => a.Select(f).Where(p).All(q) ? 1 : 0, p);
                Probe("list S count", q => l.Select(f).Count(q), p);
                Probe("list S any", q => l.Select(f).Any(q) ? 1 : 0, p);
                Probe("list S all", q => l.Select(f).All(q) ? 1 : 0, p);
                Probe("list SS count", q => l.Select(f).Select(f).Count(q), p);
                Probe("list SS any", q => l.Select(f).Select(f).Any(q) ? 1 : 0, p);
                Probe("list SS all", q => l.Select(f).Select(f).All(q) ? 1 : 0, p);
            }

            private static void Probe<T>(string label, Func<Func<T, bool>, int> run, Func<T, bool> p)
            {
                for (var round = 0; round < 3; round++)
                    run(p);
                try { Console.WriteLine(label + " " + run(null!)); }
                catch (ArgumentNullException e) { Console.WriteLine(label + " " + e.ParamName); }
                var before = GC.GetAllocatedBytesForCurrentThread();
                var answer = run(p);
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Console.WriteLine(label + " " + answer);
                Console.WriteLine("bytes " + bytes);
            }
        }
        """;

    [Theory]
    [InlineData("Release", "IFused")]
    [InlineData("Debug", "interface IStepped<")]
    public void ANullPredicateAtAPerSiteTerminalThrowsAsSystemLinqDoesAndTheNextCallAllocatesNothing(
        string configuration,
        string form)
    {
        var classic = ConsumerBuild.Run(Program, "-p:LinqLiteEnabled=false", "-p:Configuration=" + configuration);
        var generated = ConsumerBuild.Run(Program, "-p:LinqLiteEnabled=true", "-p:Configuration=" + configuration);

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        var perSite = generated.GeneratedFiles.Count(text => text.Contains(form, StringComparison.Ordinal));
        Assert.Equal(Probes / 2, perSite);
        Assert.Equal(Answers(classic.Output), Answers(generated.Output));
        Assert.Equal(Enumerable.Repeat("bytes 0", Probes), Bytes(generated.Output));
    }

    private static IEnumerable<string> Lines(string output) =>
        output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    private static IEnumerable<string> Answers(string output) =>
        Lines(output).Where(line => !line.StartsWith("bytes ", StringComparison.Ordinal));

    private static IEnumerable<string> Bytes(string output) =>
        Lines(output).Where(line => line.StartsWith("bytes ", StringComparison.Ordinal));
}

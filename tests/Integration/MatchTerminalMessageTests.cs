using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MatchTerminalMessageTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        List<int> list = new() { 1, 2, 3 };

        T.Run(() => array.Where(x => x > 9).First(x => true));
        T.Run(() => list.Select(x => x + 1).Last(x => x > 9));
        T.Run(() => array.Where(x => x > 9).Single());
        T.Run(() => list.Select(x => x + 1).Single(x => x > 9));
        T.Run(() => array.Where(x => x > 0).Single());
        T.Run(() => list.Where(x => x > 0).SingleOrDefault());
        T.Run(() => array.Select(x => x + 1).Single(x => x > 0));
        T.Run(() => list.Where(x => x > 0).SingleOrDefault(x => x > 1));
        G.Run(array, x => x + 1);

        static class G
        {
            public static void Run<E>(E[] a, Func<E, E> f)
            {
                T.Run(() => a.Select(f).Where(x => false).First(x => true));
                T.Run(() => a.Select(f).Where(x => false).Single());
                T.Run(() => a.Select(f).Where(x => true).Single());
                T.Run(() => a.Select(f).Where(x => true).SingleOrDefault(x => true));
            }
        }

        static class T
        {
            public static void Run<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().FullName + " | " + e.Message); }
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFourDistinctionsHaveFixedMessagesThatAreSystemLinqOnesByDefault(bool resourceKeys)
    {
        var mode = "-p:UseSystemResourceKeys=" + (resourceKeys ? "true" : "false");

        var classic = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(Compared(classic.Output, resourceKeys), Compared(generated.Output, resourceKeys));
        var messages = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(" | ")[1])
            .Distinct()
            .ToList();
        Assert.Equal(4, messages.Count);
        Assert.All(messages, message => Assert.Contains(' ', message));
    }

    private static IEnumerable<string> Compared(string output, bool resourceKeys) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => resourceKeys ? line.Split(" | ")[0] : line);
}

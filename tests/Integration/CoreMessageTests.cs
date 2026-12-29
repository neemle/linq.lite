using Xunit;

namespace LinqLite.Integration.Tests;

// What the new core's sinks throw carries the text System.Linq gives it, and its resource key under resource keys.
public sealed class CoreMessageTests
{
    private const string Kernel = " Walk(";

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        List<int> list = new() { 1, 2, 3 };
        int[] none = { };

        T.Run(() => array.Where(x => x > 9).First());
        T.Run(() => list.Select(x => x + 1).First(x => x > 9));
        T.Run(() => none.Where(x => x > 9).First());
        T.Run(() => array.Where(x => x > 9).Last());
        T.Run(() => list.Select(x => x + 1).Last(x => x > 9));
        T.Run(() => array.Where(x => x > 9).Single());
        T.Run(() => list.Select(x => x + 1).Single(x => x > 9));
        T.Run(() => array.Where(x => x > 0).Single());
        T.Run(() => list.Select(x => x + 1).Single(x => x > 0));
        T.Run(() => list.Where(x => x > 0).SingleOrDefault());
        T.Run(() => array.Where(x => x > 0).SingleOrDefault(x => x > 1));
        T.Run(() => array.Where(x => x > 9).Average());
        T.Run(() => list.Where(x => x > 9).Average(x => x * 2.0));
        T.Run(() => array.Where(x => x > 9).Aggregate((total, x) => total + x));
        T.Run(() => array.Where(x => x > 9).Min());
        T.Run(() => list.Where(x => x > 9).Max());
        T.Run(() => array.Where(x => x > 9).Max(x => x * 2L));
        T.Run(() => array.Where(x => x > 9).MinBy(x => -x));
        T.Run(() => list.Where(x => x > 9).Max(Comparer<int>.Default));
        T.Run(() => array.Select(x => x + 1).ElementAt(7));

        static class T
        {
            public static void Run<R>(Func<R> go)
            {
                try { Console.WriteLine("answered " + go()); }
                catch (ArgumentException e)
                {
                    Console.WriteLine(e.GetType().Name + " | " + e.Message + " | " + e.ParamName);
                }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " | " + e.Message); }
            }
        }
        """;

    private static readonly string[] Keys = ["NoElements", "NoMatch", "MoreThanOneElement", "MoreThanOneMatch"];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryRefusalOfASinkReadsAsSystemLinqReadsIt(bool resourceKeys)
    {
        var mode = "-p:UseSystemResourceKeys=" + (resourceKeys ? "true" : "false");

        var classic = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=false");
        var core = ConsumerBuild.Run(Program, mode, "-p:LinqLiteEnabled=true", "-p:LinqLiteCore=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(core.ExitCode == 0, core.BuildLog + core.Output);
        Assert.Equal(20, core.GeneratedFiles.Count(text => text.Contains(Kernel, StringComparison.Ordinal)));
        Assert.Equal(classic.Output, core.Output);
        var messages = core.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.StartsWith(nameof(InvalidOperationException), StringComparison.Ordinal))
            .Select(line => line.Split(" | ")[1])
            .Distinct()
            .ToList();
        Assert.Equal(Keys.Length, messages.Count);
        Assert.Equal(resourceKeys, messages.All(message => Keys.Contains(message)));
    }
}

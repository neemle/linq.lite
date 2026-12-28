using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SharedTerminalPathTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3, 4, 5, 6 };
        var list = new List<int> { 1, 2, 3, 4, 5, 6 };
        var texts = new[] { "a", "bb", "ccc", "dddd" };
        long sink = 0;
        Func<long> chains = () => Sites.Round(a, list, texts);
        Func<long> nothing = static () => 0;
        for (var n = 0; n < 500; n++) sink += chains() + nothing();
        var idle = Window(nothing);
        var used = Window(chains);

        Console.WriteLine(Sites.Each(a, list, texts) + " " + sink);
        Console.WriteLine(System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        Console.WriteLine(idle);
        Console.WriteLine(used);

        long Window(Func<long> call)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var n = 0; n < 2000; n++) sink += call();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        static class Sites
        {
            public static long Round(int[] a, List<int> list, string[] texts) =>
                Sum1(a) + Sum2(a) + Sum3(a) + First1(a) + First2(a) + First3(a)
                + Count1(list) + Count2(list) + Count3(list)
                + Long1(texts) + Long2(texts) + Long3(texts);

            public static string Each(int[] a, List<int> list, string[] texts) => string.Join(" ",
                Sum1(a), Sum2(a), Sum3(a), First1(a), First2(a), First3(a),
                Count1(list), Count2(list), Count3(list),
                Long1(texts), Long2(texts), Long3(texts));

            static int Sum1(int[] a) => a.Where(x => x > 1).Select(x => x * 2).Sum();
            static int Sum2(int[] a) => a.Where(x => x > 2).Select(x => x * 3).Sum();
            static int Sum3(int[] a) => a.Where(x => x % 2 == 1).Select(x => x + 100).Sum();
            static int First1(int[] a) => a.Where(x => x > 1).Select(x => x * 2).First();
            static int First2(int[] a) => a.Where(x => x > 2).Select(x => x * 3).First();
            static int First3(int[] a) => a.Where(x => x % 2 == 1).Select(x => x + 100).First();
            static int Count1(List<int> list) => list.Where(x => x > 1).Count();
            static int Count2(List<int> list) => list.Where(x => x > 3).Count();
            static int Count3(List<int> list) => list.Where(x => x % 2 == 0).Count();
            static int Long1(string[] texts) => Longer(texts, x => x.Length > 1);
            static int Long2(string[] texts) => Other(texts, x => x.Length > 2);
            static int Long3(string[] texts) => Third(texts, x => x.Length > 3);
            static int Longer<T>(T[] a, Func<T, bool> p) => a.Where(p).Count();
            static int Other<T>(T[] a, Func<T, bool> p) => a.Where(p).Count();
            static int Third<T>(T[] a, Func<T, bool> p) => a.Where(p).Count();
        }
        """;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SeveralSitesOfOneShapeAnswerAsSystemLinqAndAllocateNothingWithAndWithoutDynamicCode(bool dynamicCode)
    {
        var classic = Lines(Harness.Classic(Program).Output);

        var result = AllocationConsumer.Run(Program, "-p:DynamicCodeSupport=" + (dynamicCode ? "true" : "false"));

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var run = Lines(result.Output);
        Assert.Equal(classic[0], run[0]);
        Assert.Equal(dynamicCode.ToString(), run[1]);
        Assert.Equal(run[2], run[3]);
        Assert.True(long.Parse(classic[3]) > long.Parse(classic[2]));
        var shapes = result.GeneratedFiles
            .Where(text => text.Contains("[InterceptsLocation(", StringComparison.Ordinal));
        Assert.NotEmpty(shapes);
        Assert.All(shapes, text => Assert.Contains("IsDynamicCodeSupported", text, StringComparison.Ordinal));
    }

    private static string[] Lines(string output) => output.Trim().ReplaceLineEndings("\n").Split('\n');
}

using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CheckedConsumerTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        List<int> list = new() { 1, 2, 3 };

        foreach (var index in new[] { int.MinValue, -1, 0, 2, 3, int.MaxValue })
        {
            T.Run("array select " + index, () => array.Select(x => x + 1).ElementAt(index));
            T.Run("array select or default " + index, () => array.Select(x => x + 1).ElementAtOrDefault(index));
            T.Run("list select " + index, () => list.Select(x => x + 1).ElementAt(index));
            T.Run("list select or default " + index, () => list.Select(x => x + 1).ElementAtOrDefault(index));
            T.Run("array where " + index, () => array.Where(x => x > 1).Select(x => x + 1).ElementAt(index));
            T.Run("list where " + index, () => list.Where(x => x > 1).ElementAtOrDefault(index));
            T.Run("generic array " + index, () => G.Array(array, index));
            T.Run("generic list " + index, () => G.List(list, index));
            T.Run("generic push " + index, () => G.Push(array, index));
        }

        static class G
        {
            public static T Array<T>(T[] a, int index) => a.Select(x => x).ElementAt(index);

            public static T? List<T>(List<T> a, int index) => a.Select(x => x).ElementAtOrDefault(index);

            public static T Push<T>(T[] a, int index) => a.Select(x => x).Select(x => x).ElementAt(index);
        }

        static class T
        {
            public static void Run<R>(string label, Func<R> go)
            {
                try { Console.WriteLine(label + " = " + go()); }
                catch (Exception e)
                {
                    Console.WriteLine(label + " ! " + e.GetType().FullName + " " + (e as ArgumentException)?.ParamName);
                }
            }
        }
        """;

    [Fact]
    public void ANegativeOrExtremeIndexNeverRaisesAnOverflowInAConsumerBuiltWithOverflowChecking()
    {
        var classic = ConsumerBuild.Run(Program, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Program, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
        Assert.DoesNotContain("OverflowException", generated.Output, StringComparison.Ordinal);
        Assert.Contains("System.ArgumentOutOfRangeException index", generated.Output, StringComparison.Ordinal);
    }
}

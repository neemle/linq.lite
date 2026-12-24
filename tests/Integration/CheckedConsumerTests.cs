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

    private const string Windows = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        List<int> list = new() { 1, 2, 3 };
        int[] counts = { int.MinValue, -1, 0, 1, 2, int.MaxValue - 1, int.MaxValue };

        foreach (var a in counts)
        {
            foreach (var b in counts)
            {
                var of = " " + a + " " + b;
                T.Run("skip skip" + of, () => array.Skip(a).Skip(b).Count());
                T.Run("skip take" + of, () => array.Skip(a).Take(b).Sum());
                T.Run("take skip" + of, () => list.Take(a).Skip(b).Count());
                T.Run("take take" + of, () => list.Take(a).Take(b).Sum());
                T.Run("skip take skip" + of, () => string.Join(",", array.Skip(a).Take(b).Skip(a).ToArray()));
                T.Run("skip skip take" + of, () => string.Join(",", list.Skip(a).Skip(a).Take(b).ToList()));
                T.Run("skip take at" + of, () => list.Skip(a).Take(b).ElementAtOrDefault(a));
                T.Run("skip take last" + of, () => list.Skip(a).Take(b).LastOrDefault(x => x > 0));
                T.Run("generic" + of, () => G.Count(array, a, b));
            }
        }

        List<int> odd = new Odd { 1, 2, 3 };
        T.Run("odd count last", () => odd.Skip(1).Last());
        T.Run("odd count sum", () => odd.Skip(1).Sum());

        class Odd : List<int>, ICollection<int>
        {
            int ICollection<int>.Count => int.MinValue;
        }

        static class G
        {
            public static int Count<T>(T[] source, int a, int b) => source.Skip(a).Take(b).Skip(a).Count();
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
    public void WrappingWindowBoundsGiveWhatSystemLinqGivesInAConsumerBuiltWithOverflowChecking()
    {
        var classic = ConsumerBuild.Run(Windows, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Windows, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
        Assert.DoesNotContain("OverflowException", generated.Output, StringComparison.Ordinal);
    }

    private const string SelectWindows = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        List<int> list = new() { 1, 2, 3 };
        List<int> odd = new Odd { 1, 2, 3 };
        int[] counts = { int.MinValue, -1, 0, 1, 2, 3, int.MaxValue - 1, int.MaxValue };

        foreach (var a in counts)
        {
            foreach (var b in counts)
            {
                var of = " " + a + " " + b;
                T.Run("select skip skip" + of, () => array.Select(x => x + 1).Skip(a).Skip(b).Count());
                T.Run("select skip take" + of, () => list.Select(x => x + 1).Skip(a).Take(b).Sum());
                T.Run("select take skip" + of, () => string.Join(",", array.Select(x => x + 1).Take(a).Skip(b)
                    .ToArray()));
                T.Run("skip take select" + of, () => string.Join(",", list.Skip(a).Take(b).Select(x => x + 1)
                    .ToList()));
                T.Run("select skip at" + of, () => list.Select(x => x + 1).Skip(a).ElementAtOrDefault(b));
                T.Run("select skip last" + of, () => array.Select(x => x + 1).Skip(a).LastOrDefault());
                T.Run("generic" + of, () => G.Count(array, a, b));
                T.Run("odd count" + of, () => odd.Select(x => x + 1).Skip(a).Take(b).Count());
                T.Run("odd at" + of, () => odd.Select(x => x + 1).Skip(a).ElementAtOrDefault(b));
            }
        }

        class Odd : List<int>, ICollection<int>
        {
            int ICollection<int>.Count => int.MinValue;
        }

        static class G
        {
            public static int Count<T>(T[] source, int a, int b) =>
                source.Select(x => x).Skip(a).Take(b).Skip(a).Count();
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
    public void ASelectWindowGivesWhatSystemLinqGivesInAConsumerBuiltWithOverflowChecking()
    {
        var classic = ConsumerBuild.Run(SelectWindows, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(SelectWindows, "-p:CheckForOverflowUnderflow=true",
            "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
        Assert.DoesNotContain("OverflowException", generated.Output, StringComparison.Ordinal);
    }

    private const string FilteredWindows = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        List<int> list = new() { 1, 2, 3 };
        List<int> odd = new Odd { 1, 2, 3 };
        int[] counts = { int.MinValue, -1, 0, 1, 2, 3, int.MaxValue - 1, int.MaxValue };

        foreach (var a in counts)
        {
            foreach (var b in counts)
            {
                var of = " " + a + " " + b;
                T.Run("skip where" + of, () => array.Skip(a).Take(b).Where(x => x > 1).Count());
                T.Run("skip where at" + of, () => list.Skip(a).Where(x => x > 1).ElementAtOrDefault(b));
                T.Run("skip where last" + of, () => list.Take(a).Skip(b).Where(x => x > 1).Select(x => x + 1).Last());
                T.Run("select skip where" + of, () => list.Select(x => x + 1).Skip(a).Skip(b).Where(x => x > 1).Sum());
                T.Run("generic" + of, () => G.Count(array, a, b));
                T.Run("odd where" + of, () => odd.Skip(a).Take(b).Where(x => x > 1).Count());
                T.Run("odd where at" + of, () => odd.Select(x => x + 1).Skip(a).Where(x => x > 1).ElementAt(b));
                T.Run("where skip" + of, () => array.Where(x => x > 1).Skip(a).Skip(b).Count());
                T.Run("where skip take" + of, () => string.Join(",", list.Where(x => x > 1).Skip(a).Take(b).ToList()));
                T.Run("where skip at" + of, () => list.Where(x => x > 1).Skip(a).Skip(b).Take(3).ElementAtOrDefault(b));
                T.Run("where take skip" + of, () => array.Where(x => x > 0).Take(a).Skip(b).LastOrDefault());
                T.Run("where select take" + of, () => list.Where(x => x > 0).Select(x => x + 1).Skip(a).Take(b)
                    .ElementAtOrDefault(a));
                T.Run("select where skip" + of, () => array.Select(x => x + 1).Where(x => x > 1).Skip(a).Skip(b)
                    .Count());
                T.Run("window where skip" + of, () => list.Skip(1).Where(x => x > 0).Skip(a).Take(b)
                    .ElementAtOrDefault(b));
                T.Run("where take where skip" + of, () => array.Where(x => x > 0).Skip(a).Where(x => x > 1).Skip(b)
                    .Sum());
                T.Run("where skip where take" + of, () => list.Where(x => x > 0).Take(a).Where(x => x > 1).Skip(a)
                    .Take(b).LastOrDefault());
                T.Run("where skip select skip" + of, () => array.Where(x => x > 0).Skip(a).Select(x => x + 1).Skip(b)
                    .Count());
                T.Run("where take select skip" + of, () => list.Where(x => x > 0).Take(a).Select(x => x + 1).Skip(b)
                    .ElementAtOrDefault(a));
                T.Run("where skip select take" + of, () => list.Where(x => x > 0).Skip(a).Select(x => x + 1).Take(b)
                    .LastOrDefault());
                T.Run("where skip element" + of, () => array.Where(x => x > 0).Skip(a).ElementAt(b));
                T.Run("where skip skip element" + of, () => list.Where(x => x > 0).Skip(a).Skip(b).ElementAt(a));
                T.Run("where skip select element" + of, () => list.Where(x => x > 0).Skip(a).Select(x => x + 1)
                    .Skip(b).ElementAt(a));
                T.Run("where skip contains" + of, () => array.Where(x => x > 0).Skip(a).Take(b).Contains(2));
                T.Run("where skip skip any" + of, () => array.Where(x => x > 0).Skip(a).Skip(b).Any());
                T.Run("where skip skip last" + of, () => array.Where(x => x > 0).Skip(a).Skip(b).Last());
                T.Run("where skip skip first" + of, () => list.Where(x => x > 0).Skip(a).Skip(b).First());
                T.Run("where skip select first" + of, () => array.Where(x => x > 0).Skip(a).Select(x => x + 1).Skip(b)
                    .FirstOrDefault());
            }
        }

        T.Run("sum overflow", () => new[] { 1, int.MaxValue, 1 }.Skip(1).Where(x => x > 0).Sum());

        class Odd : List<int>, ICollection<int>
        {
            int ICollection<int>.Count => int.MinValue;
        }

        static class G
        {
            public static int Count<T>(T[] source, int a, int b) =>
                source.Select(x => x).Skip(a).Take(b).Where(x => x != null).Count();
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
    public void AWhereAfterAWindowGivesWhatSystemLinqGivesInAConsumerBuiltWithOverflowChecking()
    {
        var classic = ConsumerBuild.Run(FilteredWindows, "-p:CheckForOverflowUnderflow=true",
            "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(FilteredWindows, "-p:CheckForOverflowUnderflow=true",
            "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
        Assert.Contains("sum overflow ! System.OverflowException", generated.Output, StringComparison.Ordinal);
    }

    // Review provenance: LINQ-244, FULL pass, round 1.
    [Fact]
    public void OverflowingSkipBoundsCollapseInACheckedConsumer()
    {
        const string program = """
            using System;
            using System.Linq;

            try
            {
                Console.WriteLine(new[] { 1 }.Skip(int.MaxValue).Skip(1).Count());
            }
            catch (Exception e)
            {
                Console.WriteLine(e.GetType().Name);
            }
            """;

        var classic = ConsumerBuild.Run(program,
            "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(program,
            "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=true");

        Assert.Equal(0, classic.ExitCode);
        Assert.Equal(0, generated.ExitCode);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
    }
}

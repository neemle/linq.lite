using Xunit;

namespace LinqLite.Integration.Tests;

// Count over a List<T> subclass asks its ICollection<T>.Count and nothing else, as System.Linq does.
public sealed class WrapperForeignCountTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        Console.WriteLine("runtime " + Environment.Version.Major);
        Console.WriteLine("size optimized "
            + (AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var optimized) && optimized));

        foreach (var answer in new int?[] { 0, 7, int.MaxValue, int.MinValue, null })
        {
            Script.Answer = answer;
            T.Write("own int append", () => Sites.Append(new Own<int> { 1, 2 }, T.Item(9)));
            T.Write("own int prepend", () => Sites.Prepend(new Own<int> { 1, 2 }, T.Item(9)));
            T.Write("own pair append", () => Sites.Append(new Own<Pair> { new Pair(1) }, T.Item(new Pair(2))));
            T.Write("own pair prepend", () => Sites.Prepend(new Own<Pair> { new Pair(1) }, T.Item(new Pair(2))));
            T.Write("own text append", () => Sites.Append(new Own<string> { "a" }, T.Item("b")));
            T.Write("own text prepend", () => Sites.Prepend(new Own<string> { "a" }, T.Item("b")));
            T.Write("own box append", () => Sites.Append(new Own<Box?> { new Box(), null }, T.Item<Box?>(null)));
            T.Write("own box prepend", () => Sites.Prepend(new Own<Box?> { new Box() }, T.Item<Box?>(new Box())));
        }

        T.Write("plain int append", () => Sites.Append(new Plain<int> { 1, 2 }, T.Item(9)));
        T.Write("plain int prepend", () => Sites.Prepend(new Plain<int> { 1, 2 }, T.Item(9)));
        T.Write("plain pair append", () => Sites.Append(new Plain<Pair> { new Pair(1) }, T.Item(new Pair(2))));
        T.Write("plain pair prepend", () => Sites.Prepend(new Plain<Pair>(), T.Item(new Pair(2))));
        T.Write("plain text append", () => Sites.Append(new Plain<string> { "a" }, T.Item("b")));
        T.Write("plain text prepend", () => Sites.Prepend(new Plain<string>(), T.Item("b")));
        T.Write("plain box append", () => Sites.Append(new Plain<Box?> { null }, T.Item<Box?>(null)));
        T.Write("plain box prepend", () => Sites.Prepend(new Plain<Box?> { new Box() }, T.Item<Box?>(new Box())));

        T.Write("null int append", () => Sites.Append((List<int>)null!, T.Item(9)));
        T.Write("null text prepend", () => Sites.Prepend((List<string>)null!, T.Item("b")));

        foreach (var answer in new int?[] { 3, null })
        {
            Script.Answer = answer;
            for (var round = 0; round < 3; round++)
            {
                Release.Run("append " + answer, (source, item) => Sites.Append(source, item));
                Release.Run("prepend " + answer, (source, item) => Sites.Prepend(source, item));
            }
        }

        static class Sites
        {
            public static int Append(List<int> source, int item) => source.Append(item).Count();

            public static int Prepend(List<int> source, int item) => source.Prepend(item).Count();

            public static int Append(List<Pair> source, Pair item) => source.Append(item).Count();

            public static int Prepend(List<Pair> source, Pair item) => source.Prepend(item).Count();

            public static int Append(List<string> source, string item) => source.Append(item).Count();

            public static int Prepend(List<string> source, string item) => source.Prepend(item).Count();

            public static int Append(List<Box?> source, Box? item) => source.Append(item).Count();

            public static int Prepend(List<Box?> source, Box? item) => source.Prepend(item).Count();

            public static int Append(List<object> source, object item) => source.Append(item).Count();

            public static int Prepend(List<object> source, object item) => source.Prepend(item).Count();
        }

        static class Script
        {
            public static int? Answer;

            public static Exception? Raised;
        }

        readonly struct Pair(int number)
        {
            public readonly int Number = number;
        }

        sealed class Box
        {
        }

        sealed class Plain<TValue> : List<TValue>
        {
        }

        sealed class Own<TValue> : List<TValue>, ICollection<TValue>, IEnumerable<TValue>, ICollection
        {
            public new int Count
            {
                get
                {
                    Console.WriteLine("hidden Count");
                    return -5;
                }
            }

            int ICollection<TValue>.Count
            {
                get
                {
                    Console.WriteLine("ICollection<T>.Count");
                    if (Script.Answer is { } answer) return answer;
                    Script.Raised = new NotSupportedException("count");
                    throw Script.Raised;
                }
            }

            int ICollection.Count
            {
                get
                {
                    Console.WriteLine("ICollection.Count");
                    return -6;
                }
            }

            void ICollection<TValue>.CopyTo(TValue[] array, int index) => Console.WriteLine("CopyTo");

            IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator()
            {
                Console.WriteLine("GetEnumerator");
                return new List<TValue>().GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                Console.WriteLine("GetEnumerator");
                return new List<TValue>().GetEnumerator();
            }
        }

        static class T
        {
            public static TValue Item<TValue>(TValue value)
            {
                Console.WriteLine("item");
                return value;
            }

            public static void Write(string label, Func<int> go)
            {
                try { Console.WriteLine(label + " = " + go()); }
                catch (Exception e)
                {
                    Console.WriteLine(label + " ! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName
                        + " same " + ReferenceEquals(e, Script.Raised));
                }
            }
        }

        static class Release
        {
            public static void Run(string label, Func<List<object>, object, int> go)
            {
                var (source, item) = Held(label, go);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                Console.WriteLine(label + " kept " + source.IsAlive + " " + item.IsAlive);
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static (WeakReference Source, WeakReference Item) Held(
                string label,
                Func<List<object>, object, int> go)
            {
                List<object> source = new Own<object> { new object() };
                var item = new object();
                T.Write(label, () => go(source, item));
                Script.Raised = null;
                return (new WeakReference(source), new WeakReference(item));
            }
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Debug", "-p:CheckForOverflowUnderflow=false", "size optimized False")]
    [InlineData("-p:Configuration=Release", "-p:CheckForOverflowUnderflow=true", "size optimized False")]
    [InlineData("-p:Configuration=Release", "-p:UseSizeOptimizedLinq=true", "size optimized True")]
    [InlineData("-p:ConsumerFramework=net10.0", "-p:RollForward=LatestMajor", "size optimized False")]
    public void ASubclassCountGivesWhatSystemLinqGives(string configuration, string setting, string printed)
    {
        var result = OffAndOn.Run(Program, configuration, setting);

        Assert.Contains(printed, result.Output, StringComparison.Ordinal);
        // Rolled forward, the program runs on a runtime no older than the one of these tests: 11 on the .NET 11 leg.
        var runtime = result.Output.Split(Environment.NewLine)[0]["runtime ".Length..];
        Assert.True(
            int.Parse(runtime, System.Globalization.CultureInfo.InvariantCulture) >= Environment.Version.Major,
            result.Output);
        // The System.Linq of the runtime decides, not the one of the build: 10 lets the sum wrap, 11 checks it.
        var most = result.Output.Contains("runtime 10", StringComparison.Ordinal)
            ? "= -2147483648"
            : "! OverflowException";
        Assert.Contains("own int append " + most, result.Output, StringComparison.Ordinal);
        Assert.Contains("own text prepend ! NotSupportedException  same True", result.Output, StringComparison.Ordinal);
        Assert.Contains("null int append ! ArgumentNullException source", result.Output, StringComparison.Ordinal);
        var released = result.Output.Split(Environment.NewLine).Where(line => line.Contains(" kept ")).ToList();
        Assert.Equal(12, released.Count);
        Assert.All(released, line => Assert.EndsWith(" kept False False", line, StringComparison.Ordinal));
        Assert.Contains(result.GeneratedFiles, text => text.Contains("ICollection<", StringComparison.Ordinal));
        Assert.DoesNotContain(
            result.GeneratedFiles,
            text => text.Contains("Enumerable.Count(", StringComparison.Ordinal));
    }
}

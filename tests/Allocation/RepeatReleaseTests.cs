using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RepeatReleaseTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        Check("terminal", static () =>
        {
            var kept = new Item();
            _ = Enumerable.Repeat(kept, 3).Count();
            return new(kept);
        });
        Check("select", static () =>
        {
            var kept = new Item();
            _ = Enumerable.Repeat(kept, 3).Select(x => x.Number).Sum();
            return new(kept);
        });
        Check("null delegate", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Repeat(kept, 3).Where((Func<Item, bool>)null!).Count(); }
            catch (ArgumentNullException) { }
            return new(kept);
        });
        Check("throwing lambda", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Repeat(kept, 3).Where(x => throw new InvalidCastException()).Count(); }
            catch (InvalidCastException) { }
            return new(kept);
        });

        static void Check(string name, Func<WeakReference> run)
        {
            var element = Made(run);
            for (var pass = 0; pass < 3; pass++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Console.WriteLine(name + (element.IsAlive ? " is kept" : " is released"));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference Made(Func<WeakReference> run) => run();

        sealed class Item
        {
            public int Number => 3;
        }
        """;

    // Every chain keeps one object: the element of a Repeat, or what a lambda of a raising chain over a root captured.
    private const string Exits = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        Check("single of more than one", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Repeat(kept, 3).Single(); }
            catch (InvalidOperationException) { }
            return new(kept);
        });
        Check("first of no match", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Repeat(kept, 3).First(x => x.Number > 3); }
            catch (InvalidOperationException) { }
            return new(kept);
        });
        Check("element past the end", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Repeat(kept, 3).ElementAt(9); }
            catch (ArgumentOutOfRangeException) { }
            return new(kept);
        });
        Check("fold of none", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Repeat(kept, 3).Where(x => x.Number > 3).Aggregate((a, b) => b); }
            catch (InvalidOperationException) { }
            return new(kept);
        });
        Check("first of no match over a range", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Range(1, 3).First(x => x > kept.Number); }
            catch (InvalidOperationException) { }
            return new(kept);
        });
        Check("smallest of none over a range", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Range(1, 3).Where(x => x > kept.Number).Min(); }
            catch (InvalidOperationException) { }
            return new(kept);
        });
        Check("element past the end of a selected range", static () =>
        {
            var kept = new Item();
            try { _ = Enumerable.Range(1, 3).Select(x => x + kept.Number).ElementAt(9); }
            catch (ArgumentOutOfRangeException) { }
            return new(kept);
        });
        Check("operand", static () =>
        {
            var kept = new Item();
            _ = Data.Items.Concat(Enumerable.Repeat(kept, 3)).Count();
            return new(kept);
        });
        Check("operand walked", static () =>
        {
            var kept = new Item();
            _ = Data.Items.Where(x => x.Number > 0).Concat(Enumerable.Repeat(kept, 3)).Last();
            return new(kept);
        });
        Check("operand behind a null first operand", static () =>
        {
            var kept = new Item();
            try { _ = Data.None.Concat(Enumerable.Repeat(kept, 3)).Count(); }
            catch (ArgumentNullException) { }
            return new(kept);
        });
        Check("operand behind a null list", static () =>
        {
            var kept = new Item();
            try { _ = Data.NoList.Concat(Enumerable.Repeat(kept, 3)).ToArray(); }
            catch (ArgumentNullException) { }
            return new(kept);
        });
        Check("operand before a null delegate", static () =>
        {
            var kept = new Item();
            try { _ = Data.Items.Concat(Enumerable.Repeat(kept, 3)).Where((Func<Item, bool>)null!).Count(); }
            catch (ArgumentNullException) { }
            return new(kept);
        });
        Check("operand before a throwing lambda", static () =>
        {
            var kept = new Item();
            try
            {
                _ = Data.Items.Concat(Enumerable.Repeat(kept, 3))
                    .Where(x => throw new InvalidCastException()).Count();
            }
            catch (InvalidCastException) { }
            return new(kept);
        });
        Check("operand of a raising terminal", static () =>
        {
            var kept = new Item();
            try { _ = Data.Items.Concat(Enumerable.Repeat(kept, 3)).Single(); }
            catch (InvalidOperationException) { }
            return new(kept);
        });
        Check("operand behind a repeated root", static () =>
        {
            var kept = new Item();
            _ = Enumerable.Repeat(Data.Items[0], 2).Concat(Enumerable.Repeat(kept, 3)).Count();
            return new(kept);
        });

        static void Check(string name, Func<WeakReference> run)
        {
            var element = Made(run);
            for (var pass = 0; pass < 3; pass++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Console.WriteLine(name + (element.IsAlive ? " is kept" : " is released"));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference Made(Func<WeakReference> run) => run();

        static class Data
        {
            public static readonly Item[] Items = { new Item(), new Item() };
            public static readonly Item[] None = null!;
            public static readonly List<Item> NoList = null!;
        }

        sealed class Item
        {
            public int Number => 3;
        }
        """;

    [Fact]
    public void NoSlotKeepsAnElementOrACaptureAliveAfterARaiseOverARootOrBesideAnOperand()
    {
        var result = AllocationConsumer.Run(Exits, "-p:Configuration=Release", "-p:TieredCompilation=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        // Each chain's root, operand, links and terminal are intercepted calls.
        Assert.Equal(45, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        string[] names =
        [
            "single of more than one", "first of no match", "element past the end", "fold of none",
            "first of no match over a range", "smallest of none over a range",
            "element past the end of a selected range", "operand", "operand walked",
            "operand behind a null first operand", "operand behind a null list", "operand before a null delegate",
            "operand before a throwing lambda", "operand of a raising terminal", "operand behind a repeated root",
        ];
        Assert.Equal(
            names.Select(name => name + " is released"),
            result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void NoSlotKeepsTheRepeatedElementAliveAfterItsChain()
    {
        var result = AllocationConsumer.Run(Program, "-p:Configuration=Release", "-p:TieredCompilation=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        Assert.Equal(
            ["terminal is released", "select is released", "null delegate is released", "throwing lambda is released"],
            result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }
}

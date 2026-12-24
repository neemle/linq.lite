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

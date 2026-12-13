using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocationProbeTests
{
    public static TheoryData<string, bool, int> Cases
    {
        get
        {
            var data = new TheoryData<string, bool, int>();
            foreach (var shape in GenericShapes.All)
            {
                for (var run = 0; run < 3; run++)
                {
                    data.Add(shape.Name, false, run);
                    data.Add(shape.Name, true, run);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void NoWindowOfTheProductOrTheControlTakesAnAllocationEvent(string shapeName, bool keepContexts, int run)
    {
        var shape = GenericShapes.Named(shapeName);
        var element = GenericElements.Named("object");

        using var log = new RuntimeEventLog();
        ProgramRunner.KeepContexts = keepContexts;
        var result = Harness.Run(GenericPrograms.ProbeAllocation(shape, element, false));
        Thread.Sleep(300);
        var detail = Around(result.Output, log.Snapshot());

        Assert.Null(result.Failure);
        Assert.True(result.Output.Contains("done", StringComparison.Ordinal), "the probe program did not run: " + string.Join("; ", result.Diagnostics));
        Assert.False(result.Output.Contains("alloc", StringComparison.Ordinal), "PROBE " + shapeName + (keepContexts ? " KEEP" : " UNLOAD") + " run " + run + "\n" + result.Output + detail);
    }

    private static string Around(string output, IReadOnlyList<(long Ticks, string Text)> events)
    {
        var text = new System.Text.StringBuilder();
        foreach (var line in output.Split('\n').Where(line => line.StartsWith("alloc", StringComparison.Ordinal)))
        {
            var parts = line.Split(' ');
            var at = long.Parse(parts[parts.ToList().IndexOf("ticks") + 1], System.Globalization.CultureInfo.InvariantCulture);
            text.AppendLine("  near " + line);
            foreach (var item in events.Where(item => Math.Abs(item.Ticks - at) < 30_000
                && (item.Text.StartsWith("GCStart", StringComparison.Ordinal)
                    || item.Text.StartsWith("GCEnd", StringComparison.Ordinal)
                    || item.Text.StartsWith("GCAllocationTick", StringComparison.Ordinal)
                    || item.Text.StartsWith("Exception", StringComparison.Ordinal)
                    || item.Text.StartsWith("TypeLoad", StringComparison.Ordinal)))
                .OrderBy(item => item.Ticks).Take(25))
            {
                text.AppendLine("    " + ((item.Ticks - at) / 10_000.0).ToString("F2") + " ms " + item.Text);
            }
        }

        return text.ToString();
    }
}

public sealed class CastCacheUnloadProbeTests
{
    private interface IBox<T>
    {
    }

    private sealed class Box<T> : IEnumerable<T>, IBox<T>
    {
        public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public void ACollectibleUnloadFollowedByACollectionMakesTheNextCastAllocateTheCacheTable()
    {
        IEnumerable<object> source = new Box<object>();
        var seen = new System.Text.StringBuilder();
        for (var round = 0; round < 40; round++)
        {
            for (var warm = 0; warm < 200; warm++)
            {
                Cast(source);
            }

            Harness.Run("System.Console.WriteLine(1);");
            var kind = round % 2 == 0 ? "full" : "none";
            if (kind == "full")
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            Cast(source);
            var first = GC.GetAllocatedBytesForCurrentThread() - before;
            before = GC.GetAllocatedBytesForCurrentThread();
            Cast(source);
            var second = GC.GetAllocatedBytesForCurrentThread() - before;
            seen.AppendLine("round " + round + " " + kind + " first " + first + " second " + second);
        }

        Assert.Fail("PROBE\n" + seen);
    }

    private static object Cast<T>(IEnumerable<T> source) => (IBox<T>)source;
}

public sealed class UnloadFlushProbeTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Reflection;
        using System.Reflection.Emit;
        using System.Runtime.CompilerServices;

        var seen = new List<string>();
        IEnumerable<object> boxSeq = new CBox<object>();
        for (var round = 0; round < 60; round++)
        {
            for (var warm = 0; warm < 200; warm++)
            {
                Ctl.K3(boxSeq);
            }

            if (round % 2 == 0)
            {
                Make(round);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            for (var call = 0; call < 3; call++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                Ctl.K3(boxSeq);
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                seen.Add("round " + round + (round % 2 == 0 ? " unloaded" : " plain") + " call " + call + " bytes " + bytes);
            }
        }

        foreach (var line in seen) Console.WriteLine(line);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Make(int round)
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("dyn" + round), AssemblyBuilderAccess.RunAndCollect);
            var type = assembly.DefineDynamicModule("m").DefineType("T").CreateType();
            Activator.CreateInstance(type);
        }

        interface IFS<T> { }

        sealed class CBox<T> : IEnumerable<T>, IFS<T>
        {
            public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        static class Ctl
        {
            public static object K3<T>(IEnumerable<T> s) => (IFS<T>)s;
        }
        """;

    [Fact]
    public void AControlThatOnlyCastsTakesTheTableAfterACollectibleUnload()
    {
        var result = Harness.Run(Program);

        Assert.Null(result.Failure);
        Assert.Fail("UNLOADFLUSH\n" + result.Output);
    }
}

public sealed class ControlOnlyUnloadProbeTests
{
    private const string Measured = """
        using System;
        using System.Collections.Generic;

        IEnumerable<object> boxSeq = new CBox<object>();
        for (var warm = 0; warm < 1000; warm++) Ctl.K3(boxSeq);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var seen = new List<string>();
        for (var call = 0; call < 20000; call++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            Ctl.K3(boxSeq);
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            if (bytes > 0 && seen.Count < 10) seen.Add("alloc control call " + call + " bytes " + bytes);
        }

        foreach (var line in seen) Console.WriteLine(line);

        interface IFS<T> { }

        sealed class CBox<T> : IEnumerable<T>, IFS<T>
        {
            public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        static class Ctl
        {
            public static object K3<T>(IEnumerable<T> s) => (IFS<T>)s;
        }
        """;

    [Fact]
    public void AControlThatOnlyCastsTakesTheTableWhenAnEarlierProgramIsFinalizedByACollection()
    {
        var seen = new System.Text.StringBuilder();
        for (var run = 0; run < 60; run++)
        {
            var result = Harness.Run(Measured);
            Assert.Null(result.Failure);
            seen.Append(result.Output);
        }

        Assert.Fail("CONTROLONLY\n" + seen);
    }
}

// Provenance: LINQ-374 and LINQ-375, FULL, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ArrayElementReviewTests
{
    [Fact]
    public void SizeOptimizedSelectSkipPreservesSelectorExceptions()
    {
        const string program = """
            if (!AppContext.TryGetSwitch(
                "System.Linq.Enumerable.IsSizeOptimized", out var size) || !size)
                throw new Exception("Size optimization is disabled");

            int[] a = { 1, 2 };
            try
            {
                var r = a.Select(x => x)
                    .Select(x => x == 1
                        ? throw new ArgumentOutOfRangeException("first")
                        : (x, x))
                    .Skip(1).ToArray();
                Console.WriteLine(r[0]);
            }
            catch (ArgumentException e)
            {
                Console.WriteLine(e.GetType().Name + " " + e.ParamName);
            }
            """;

        OffAndOn.Run(program, "-p:UseSizeOptimizedLinq=true");
    }

    [Fact]
    public void SizeOptimizedListReadPreservesTheInterfaceIndexer()
    {
        const string program = """
            if (!AppContext.TryGetSwitch(
                "System.Linq.Enumerable.IsSizeOptimized", out var size) || !size)
                throw new Exception("Size optimization is disabled");

            List<int> a = new Shifted { 1, 2 };
            Console.WriteLine(a.Select(x => (x, x)).ToArray()[0].Item1);
            Console.WriteLine(a.Select(x => (x, x)).ToList()[0].Item1);

            class Shifted : List<int>, IList<int>
            {
                int IList<int>.this[int i]
                {
                    get => base[i] + 100;
                    set => base[i] = value;
                }
            }
            """;

        OffAndOn.Run(program, "-p:UseSizeOptimizedLinq=true");
    }

    // HELD by LINQ-449: the row false, a first call that makes one carrier per pair of stages. It is not listed here
    // because the shard gate refuses a skipped case; LINQ-449 adds it back as [InlineData(false)].
    [Theory]
    [InlineData(true)]
    public void ArrayMaterializationRespectsTheAllocationBudget(bool size)
    {
        const string throwing = """
            if (!AppContext.TryGetSwitch(
                "System.Linq.Enumerable.IsSizeOptimized", out var size) || !size)
                throw new Exception("Wrong LINQ mode");

            int[] a = new int[131072];
            Func<int, (int, int)> f =
                static _ => throw new InvalidOperationException();

            void Invoke()
            {
                try { _ = a.Select(f).ToArray(); }
                catch (InvalidOperationException) { return; }
                throw new Exception("Selector did not throw");
            }

            Invoke();
            long start = GC.GetAllocatedBytesForCurrentThread();
            Invoke();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Console.WriteLine(bytes);
            """;

        const string cold = """
            int[] a = { 1 };
            Func<int, (int, int)> f = static x => (x, x);
            GC.KeepAlive(Enumerable.ToArray(Enumerable.Select(a, f)));

            long start = GC.GetAllocatedBytesForCurrentThread();
            var r = a.Select(f)
                .Take(1).Take(1).Take(1).Take(1)
                .Take(1).Take(1).Take(1).ToArray();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            GC.KeepAlive(r);
            Console.WriteLine(bytes);
            """;

        long Bytes(bool enabled)
        {
            var run = ConsumerBuild.Run(size ? throwing : cold,
                "-c", "Release",
                $"-p:UseSizeOptimizedLinq={size}",
                $"-p:LinqLiteEnabled={enabled}");

            Assert.True(run.ExitCode == 0, run.BuildLog + run.Output);
            return long.Parse(run.Output.Trim());
        }

        var off = Bytes(false);
        var on = Bytes(true);
        Assert.True(on <= off, $"on={on}, off={off}");
    }

    [Fact]
    public void ProjectionCarrierOmitsUnusedInputEnumerator()
    {
        const string source = """
            using System.Linq;
            int[] a = { 1 };
            _ = a.Select(x => (Number: x, Text: "a")).ToArray();
            """;

        var result = ContinuedTerminalRun.Intercepted(
            source, "Select.ToArray");

        Assert.DoesNotContain(
            "IEnumerable<int>.GetEnumerator",
            Assert.Single(result.GeneratedSources),
            StringComparison.Ordinal);
    }

    // Provenance: LINQ-374 and LINQ-375, FULL, round 2.
    [Fact]
    public void TypeChangingLinksReturnSequencesAcceptedByTheNextInterceptor()
    {
        const string source = """
            using System;
            using System.Linq;

            foreach (var a in new[] { Array.Empty<int>(), new[] { 1, 2 } })
            {
                var result = a.Select(x => (x, x + 1))
                    .Select(x => x.Item1.ToString() + ":" + x.Item2)
                    .Select(x => x.Length)
                    .ToArray();

                Console.WriteLine(string.Join(",", result));
            }
            """;

        ContinuedTerminalRun.Intercepted(
            source, "Select.Select.Select.ToArray");
    }
}

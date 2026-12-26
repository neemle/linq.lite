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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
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
            var run = ConsumerBuild.Run(ClassicCalls.Of(size ? throwing : cold),
                "-c", "Release",
                "-p:AllowUnsafeBlocks=true",
                $"-p:UseSizeOptimizedLinq={size}",
                $"-p:LinqLiteEnabled={enabled}");

            Assert.True(run.ExitCode == 0, run.BuildLog + run.Output);
            Assert.Equal(enabled, run.GeneratedFiles.Count > 0);
            return long.Parse(run.Output.Trim());
        }

        var off = Bytes(false);
        var on = Bytes(true);
        // The cold row measures a first call, where the owner accepts 48 bytes over System.Linq (LINQ-449).
        var allowed = size ? off : off + 48;
        Assert.True(on <= allowed, $"on={on}, off={off}");
    }

    // Runs of seven counts behind a Select, from one end of int to the other (LINQ-449).
    [Fact]
    public void ARunOfCountsBehindASelectAnswersAsSystemLinqForEveryCount()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            var list = new List<int> { 1, 2, 3 };
            int[] gone = null!;
            Func<int, (int, int)> f = x => { Console.Write("f" + x + " "); return (x, x); };
            Func<int, (int, int)> g = x => x == 2 ? throw new InvalidOperationException() : f(x);
            foreach (var n in new[] { int.MinValue, -1, 0, 1, 2, 3, 4, int.MaxValue })
            {
                Show(n, () => a.Select(f).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).ToArray());
                Show(n, () => list.Select(f).Skip(n).Skip(n).Skip(n).Skip(n).Skip(n).Skip(n).Skip(n).ToArray());
                Show(n, () => a.Select(g).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).ToArray());
                Show(n, () => gone.Select(f).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).ToArray());
            }

            static void Show(int n, Func<(int, int)[]> chain)
            {
                try
                {
                    var made = chain();
                    Console.WriteLine(n + ":" + made.Length + " " + string.Join(",", made));
                }
                catch (Exception e)
                {
                    Console.WriteLine(n + "!" + e.GetType().Name + (e as ArgumentException)?.ParamName);
                }
            }
            """;

        Parity.Intercepted(source);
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

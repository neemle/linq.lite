using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayPoolTests
{
    private const string Marker = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var items = new int[1000];
        for (var i = 0; i < items.Length; i++) items[i] = 0x5A5A0000 + i + 1;
        var results = new List<int>();
        var kept = new List<object>();
        for (var round = 0; round < 3; round++)
        {
            results.Add(Chain(items, int.MaxValue, kept));
            results.Add(Chain(items, 700, kept));
            results.Add(Chain(items, 5, kept));
            results.Add(Generic(items, int.MaxValue, kept));
            results.Add(Generic(items, 700, kept));
            results.Add(Page(items, int.MaxValue, kept));
            results.Add(Page(items, 700, kept));
            results.Add(Page(items, 30, kept));
            results.Add(Mapped(items, int.MaxValue, kept));
            results.Add(Mapped(items, 700, kept));
            results.Add(Mapped(items, 30, kept));
        }
        Console.WriteLine(string.Join(",", results));
        GC.KeepAlive(kept);

        static int Chain(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = items.Where(x => ++seen == fail ? throw new InvalidOperationException("boom") : x > 0)
                    .ToArray();
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Page(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = items.Where(x => ++seen == fail ? throw new InvalidOperationException("boom") : x > 0)
                    .Skip(3).Take(900).ToArray();
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Mapped(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = items.Where(x => x > 0).Skip(3)
                    .Select(x => ++seen == fail ? throw new InvalidOperationException("boom") : x).ToArray();
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Generic(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = G.Buffered(
                    items,
                    x => ++seen == fail ? throw new InvalidOperationException("boom") : x > 0,
                    x => x + 1);
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static class G
        {
            public static U[] Buffered<T, U>(T[] a, Func<T, bool> p, Func<T, U> f) => a.Where(p).Select(f).ToArray();
        }
        """;

    private const string References = """
        using System;
        using System.Buffers;
        using System.Collections.Generic;
        using System.Linq;

        var boxed = new Boxed[1000];
        var held = new Held[1000];
        for (var i = 0; i < boxed.Length; i++)
        {
            boxed[i] = new Boxed(i);
            held[i] = new Held(boxed[i]);
        }

        var seen = 0;
        var fail = 0;
        Func<bool> next = () => ++seen == fail ? throw new InvalidOperationException("boom") : true;
        var chains = new Func<int>[]
        {
            () => boxed.Where(x => next()).ToArray().Length,
            () => held.Where(x => next()).ToArray().Length,
            () => boxed.Where(x => next()).Skip(3).Take(900).ToArray().Length,
            () => held.Where(x => next()).Skip(3).Take(900).ToArray().Length,
            () => boxed.Where(x => next()).ToList().Count,
            () => held.Where(x => next()).ToList().Count,
            () => G.Arrayed(boxed, x => next()),
            () => G.Arrayed(held, x => next()),
            () => G.Listed(boxed, x => next()),
            () => G.Listed(held, x => next()),
        };
        var results = new List<int>();
        foreach (var at in new[] { int.MaxValue, 700, 30 })
        {
            foreach (var chain in chains)
            {
                seen = 0;
                fail = at;
                try
                {
                    results.Add(chain());
                }
                catch (InvalidOperationException)
                {
                    results.Add(-1);
                }
            }
        }
        Console.WriteLine(string.Join(",", results));
        Console.WriteLine(Readable<Boxed>(x => x is not null) + Readable<Held>(x => x.Reference is not null));

        static int Readable<T>(Func<T, bool> holds)
        {
            var found = 0;
            var rented = new List<T[]>();
            for (var size = 16; size <= 512; size <<= 1)
            {
                for (var take = 0; take < 8; take++)
                {
                    var buffer = ArrayPool<T>.Shared.Rent(size);
                    rented.Add(buffer);
                    found += buffer.Count(holds);
                }
            }
            return found;
        }

        static class G
        {
            public static int Arrayed<T>(T[] a, Func<T, bool> p) => a.Where(p).ToArray().Length;

            public static int Listed<T>(T[] a, Func<T, bool> p) => a.Where(p).ToList().Count;
        }

        sealed class Boxed(int value)
        {
            public int Value { get; } = value;
        }

        readonly struct Held(Boxed reference)
        {
            public Boxed Reference { get; } = reference;
        }
        """;

    private const string RetentionProgram = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        Fill();
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Console.WriteLine(Boxed.Weak.Count(w => w.IsAlive));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Fill()
        {
            var items = new int[3000];
            for (var i = 0; i < items.Length; i++) items[i] = i;
            var kept = G.Kept(items, x => x % 2 == 0, x => new Boxed(x));
            var again = G.Chained(items, x => x % 2 == 1, x => x + 1, x => new Boxed(x));
            var closed = items.Where(x => x % 3 == 0).Select(x => new Boxed(x)).ToArray();
        }

        static class G
        {
            public static U[] Kept<T, U>(T[] a, Func<T, bool> p, Func<T, U> f) => a.Where(p).Select(f).ToArray();

            public static V[] Chained<T, U, V>(T[] a, Func<T, bool> p, Func<T, U> f, Func<U, V> g)
                => a.Where(p).Select(f).Select(g).ToArray();
        }

        sealed class Boxed
        {
            public static readonly List<WeakReference> Weak = new();

            public Boxed(int value)
            {
                Value = value;
                Weak.Add(new WeakReference(this));
            }

            public int Value { get; }
        }
        """;

    [Fact]
    public void BufferedToArrayCallsThatAnswerOrThrowGiveTheAnswersOfSystemLinq()
    {
        var generated = Harness.Run(Marker);
        var classic = Harness.Classic(Marker);

        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal(classic.Output, generated.Output);
    }

    [Fact]
    public void NoReferenceIsReadableInThePoolAfterBufferedCallsThatAnswerOrThrow()
    {
        var generated = Harness.Run(References);
        var classic = Harness.Classic(References);

        Assert.NotEmpty(generated.GeneratedSources);
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(classic.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[0], lines[0]);
        Assert.Equal("0", lines[1]);
    }

    [Fact]
    public void ElementsDroppedAfterABufferedToArrayAreNotKeptAliveByThePool()
    {
        var classic = Harness.Classic(RetentionProgram);
        var generated = Harness.Run(RetentionProgram);

        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal("0", classic.Output.Trim());
        Assert.Equal("0", generated.Output.Trim());
    }
}

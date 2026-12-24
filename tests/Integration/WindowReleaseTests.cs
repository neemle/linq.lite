using Xunit;

namespace LinqLite.Integration.Tests;

// After a result, a collapse, a count that throws or a raise, no carrier keeps the source alive, and the same site
// works again as on its first call.
public sealed class WindowReleaseTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        for (var round = 0; round < 3; round++)
        {
            foreach (var (name, run) in Cases.Arrays) Cases.Report(name, Cases.Array(run));
            foreach (var (name, run) in Cases.Lists) Cases.Report(name, Cases.List(run));
        }

        static class Cases
        {
            public static readonly (string, Func<int[], object>)[] Arrays =
            [
                ("result", a => a.Skip(1).Take(2).Count()),
                ("first link takes nothing", a => a.Take(0).Count()),
                ("second link takes nothing", a => a.Skip(1).Take(0).Count()),
                ("third link skips all", a => a.Take(2).Skip(1).Skip(5).Count()),
                ("fourth link skips all", a => a.Take(3).Skip(1).Take(5).Skip(9).Count()),
                ("fifth link takes nothing", a => a.Take(5).Take(5).Take(5).Take(5).Take(-1).Count()),
                ("count throws at the second link", a => a.Skip(1).Take(Throw()).Count()),
                ("count throws at the third link", a => a.Skip(1).Take(2).Skip(Throw()).Count()),
                ("count throws at the fourth link", a => a.Skip(1).Take(3).Skip(1).Skip(Throw()).Count()),
                ("raise past the end", a => a.Skip(9).First()),
                ("raise at an index", a => a.Skip(1).ElementAt(10)),
                ("raise on two", a => a.Skip(1).Single()),
                ("raise on a collapsed chain", a => a.Take(2).Skip(5).Last()),
                ("lambda throws", a => a.Skip(1).First(x => x > Throw())),
                ("lambda throws from the end", a => a.Skip(1).Last(x => x > Throw())),
                ("null lambda", a => a.Skip(1).Count((Func<int, bool>)null!)),
                ("null lambda over four links", a => a.Skip(1).Take(3).Skip(1).Take(1).Any((Func<int, bool>)null!)),
                ("copied", a => string.Join(",", a.Skip(1).Take(3).ToArray())),
                ("generic", a => Generic(a)),
                ("generic collapsed", a => Collapsed(a)),
                ("select result", a => a.Select(x => x + 1).Skip(1).Take(2).Sum()),
                ("select past the length", a => a.Select(x => x + 1).Skip(9).Count()),
                ("select take nothing", a => a.Select(x => x + 1).Skip(1).Take(0).Count()),
                ("select count throws", a => a.Select(x => x + 1).Skip(1).Take(Throw()).Count()),
                ("select lambda throws", a => a.Select(x => x > 0 ? Throw() : x).Skip(1).First()),
                ("select raise", a => a.Select(x => x + 1).Skip(9).Take(1).Last()),
                ("window then select", a => string.Join(",", a.Skip(1).Select(x => x + 1).ToArray())),
                ("generic select", a => Selected(a, 1)),
                ("generic select past the length", a => Selected(a, 9)),
                ("generic select take nothing", a => Nothing(a)),
                ("generic select count throws", a => Thrown(a)),
                ("generic window then select", a => Mapped(a)),
                ("where result", a => a.Skip(1).Take(3).Where(x => x > 2).Sum()),
                ("where raise", a => a.Skip(1).Where(x => x > 9).First()),
                ("where lambda throws", a => a.Skip(1).Where(x => x > Throw()).Count()),
                ("where null lambda", a => a.Skip(1).Where((Func<int, bool>)null!).Count()),
                ("where terminal null lambda", a => a.Skip(1).Where(x => x > 0).Any((Func<int, bool>)null!)),
                ("where collapsed", a => a.Take(2).Skip(3).Where(x => x > 0).Count()),
                ("where over a collapsed chain null lambda", a => a.Take(0).Where((Func<int, bool>)null!).Count()),
                ("where nested", a => string.Join(",", a.Skip(1).Where(x => x > 2).Select(x => x + 1)
                    .Where(x => x > 3).Select(x => x * 2).ToArray())),
                ("where nested throws", a => a.Skip(1).Where(x => x > 1).Select(x => x + 1).Where(x => x > Throw())
                    .Select(x => x * 2).Last()),
                ("select where", a => a.Select(x => x + 1).Skip(1).Where(x => x > 0).Count()),
                ("generic where", a => Filtered(a, 1)),
                ("generic where collapsed", a => Filtered(a, 9)),
                ("generic select where", a => Sifted(a)),
                ("generic select where throws", a => Broken(a)),
                ("skip take result", a => a.Where(x => x > 1).Skip(1).Take(2).Sum()),
                ("skip take count", a => a.Where(x => x > 1).Skip(1).Count()),
                ("skip take first", a => a.Where(x => x > 1).Select(x => x + 1).Skip(1).First()),
                ("skip take nothing at the second link", a => a.Where(x => x > 0).Take(0).Count()),
                ("skip take nothing at the third link", a => a.Where(x => x > 0).Skip(1).Take(-1).Count()),
                ("skip take past the end", a => a.Where(x => x > 0).Take(2).Skip(2).Sum()),
                ("skip take past the end at the fourth link", a => a.Where(x => x > 0).Skip(1).Take(2).Skip(5)
                    .Count()),
                ("skip take count throws at the second link", a => a.Where(x => x > 0).Skip(Throw()).Count()),
                ("skip take count throws at the third link", a => a.Where(x => x > 0).Take(2).Skip(Throw()).Count()),
                ("skip take count throws at the fourth link", a => a.Where(x => x > 0).Skip(1).Take(2).Take(Throw())
                    .Count()),
                ("skip take dead skip", a => a.Where(x => x > 1).Skip(0).Last()),
                ("skip take dead skips", a => a.Where(x => x > 1).Skip(-1).Skip(0).Sum()),
                ("skip take predicate throws", a => a.Where(x => x > Throw()).Skip(1).First()),
                ("skip take selector throws", a => a.Where(x => x > 0).Select(x => Throw()).Take(2).Sum()),
                ("skip take raise", a => a.Where(x => x > 1).Skip(9).First()),
                ("skip take raise at an index", a => a.Where(x => x > 1).Take(2).ElementAt(2)),
                ("skip take null lambda", a => a.Where(x => x > 1).Take(2).Count((Func<int, bool>)null!)),
                ("skip take null source", a => ((int[])null!).Where(x => x > 1).Skip(1).Count()),
                ("skip take copied", a => string.Join(",", a.Where(x => x > 1).Skip(1).Take(2).ToArray())),
                ("skip take where", a => a.Where(x => x > 1).Skip(1).Where(x => x > 2).Sum()),
                ("skip take where nested", a => string.Join(",", a.Where(x => x > 0).Take(4).Where(x => x > 1)
                    .Select(x => x + 1).Where(x => x > 2).ToList())),
                ("generic skip take", a => Partitioned(a, 2)),
                ("generic skip take collapsed", a => Partitioned(a, 0)),
                ("generic skip take select", a => Shaped(a)),
            ];

            public static readonly (string, Func<List<int>, object>)[] Lists =
            [
                ("result", a => a.Skip(1).Take(2).Sum()),
                ("first link takes nothing", a => a.Take(0).Count()),
                ("third link skips all", a => a.Take(2).Skip(1).Skip(5).Count()),
                ("fourth link skips all", a => a.Take(3).Skip(1).Take(5).Skip(9).ToList().Count),
                ("count throws at the second link", a => a.Skip(1).Take(Throw()).Count()),
                ("count throws at the fourth link", a => a.Skip(1).Take(3).Skip(1).Skip(Throw()).Count()),
                ("raise past the end", a => a.Skip(9).First()),
                ("lambda throws", a => a.Skip(1).All(x => x > Throw())),
                ("copied", a => string.Join(",", a.Skip(1).Take(3).ToList())),
                ("generic", a => Generic(a)),
                ("select dead skip", a => a.Select(x => x + 1).Skip(0).Sum()),
                ("select skip", a => a.Select(x => x + 1).Skip(1).ToList().Count),
                ("select take nothing", a => a.Select(x => x + 1).Take(0).Count()),
                ("select count throws", a => a.Select(x => x + 1).Skip(1).Take(Throw()).Count()),
                ("select lambda throws under a dead skip", a => a.Select(x => x > 0 ? Throw() : x).Skip(-1).Sum()),
                ("generic select", a => Selected(a, 1)),
                ("generic window then select", a => Mapped(a)),
                ("where result", a => a.Skip(1).Take(3).Where(x => x > 2).Sum()),
                ("where lambda throws", a => a.Skip(1).Where(x => x > Throw()).ToList().Count),
                ("where raise", a => a.Skip(9).Where(x => x > 0).Last()),
                ("select dead skip where", a => a.Select(x => x + 1).Skip(0).Where(x => x > 0).Count()),
                ("select dead skip where throws", a => a.Select(x => x + 1).Skip(-1).Where(x => x > Throw()).Sum()),
                ("generic where", a => Filtered(a, 1)),
                ("generic select where", a => Sifted(a)),
                ("skip take result", a => a.Where(x => x > 1).Skip(1).Take(2).Sum()),
                ("skip take first", a => a.Where(x => x > 1).Skip(1).First()),
                ("skip take dead skip", a => a.Where(x => x > 1).Skip(0).Sum()),
                ("skip take collapsed", a => a.Where(x => x > 1).Take(2).Skip(3).ToList().Count),
                ("skip take lambda throws", a => a.Where(x => x > Throw()).Take(2).Count()),
                ("skip take where raise", a => a.Where(x => x > 1).Take(2).Where(x => x > 9).Last()),
                ("generic skip take", a => Partitioned(a, 2)),
            ];

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference Array(Func<int[], object> run)
            {
                var source = new[] { 1, 2, 3, 4, 5 };
                Write(() => run(source));
                return new WeakReference(source);
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference List(Func<List<int>, object> run)
            {
                var source = new List<int> { 1, 2, 3, 4, 5 };
                Write(() => run(source));
                return new WeakReference(source);
            }

            public static void Report(string name, WeakReference source)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                Console.WriteLine(name + " kept " + source.IsAlive);
            }

            private static void Write(Func<object> run)
            {
                try { Console.WriteLine(run()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }

            private static int Throw() => throw new NotSupportedException("count");

            private static int Generic<T>(T[] a) => a.Skip(1).Take(3).Count();

            private static int Generic<T>(List<T> a) => a.Skip(1).Take(3).Count();

            private static int Collapsed<T>(T[] a) => a.Take(2).Skip(3).Count();

            private static int Selected<T>(T[] a, int skip) => a.Select(x => x).Skip(skip).Take(3).Count();

            private static int Selected<T>(List<T> a, int skip) => a.Select(x => x).Skip(skip).Take(3).Count();

            private static int Nothing<T>(T[] a) => a.Select(x => x).Take(2).Take(0).Count();

            private static int Thrown<T>(T[] a) => a.Select(x => x).Skip(1).Take(Throw()).Count();

            private static int Mapped<T>(T[] a) => a.Skip(1).Select(x => x).Take(3).Count();

            private static int Mapped<T>(List<T> a) => a.Skip(1).Select(x => x).Take(3).Count();

            private static int Filtered<T>(T[] a, int skip) => a.Take(4).Skip(skip).Where(x => x != null).Count();

            private static int Filtered<T>(List<T> a, int skip) => a.Take(4).Skip(skip).Where(x => x != null).Count();

            private static int Sifted<T>(T[] a) => a.Select(x => x).Skip(1).Where(x => x != null).Select(x => x)
                .Count();

            private static int Sifted<T>(List<T> a) => a.Select(x => x).Skip(1).Where(x => x != null).Select(x => x)
                .Count();

            private static int Partitioned<T>(T[] a, int take) => a.Where(x => x != null).Skip(1).Take(take)
                .Count();

            private static int Partitioned<T>(List<T> a, int take) => a.Where(x => x != null).Skip(1).Take(take)
                .Count();

            private static int Shaped<T>(T[] a) => a.Where(x => x != null).Select(x => x).Skip(1).Where(x => x != null)
                .Count();

            private static int Broken<T>(T[] a) => a.Select(x => x).Skip(1).Where(x => Throw() > 0).Select(x => x)
                .Count();
        }
        """;

    [Fact]
    public void NoPathOfAWindowChainKeepsItsSourceAndEverySiteWorksAgain()
    {
        var result = Parity.Intercepted(Program);

        Assert.DoesNotContain("kept True", result.Output, StringComparison.Ordinal);
    }
}

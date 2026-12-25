using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainTextLengthTests
{
    private const int Short = 16;

    public static TheoryData<RootKind, string, TerminalKind> Patterns()
    {
        string[] patterns = ["W", "S", "WS", "T", "K", "SK", "SKT", "WT", "WST", "XY"];
        var rows = new TheoryData<RootKind, string, TerminalKind>();
        foreach (var pattern in patterns)
        {
            rows.Add(RootKind.Array, pattern, TerminalKind.Count);
            rows.Add(RootKind.Array, pattern, TerminalKind.CountPredicate);
            if (pattern != "K")
            {
                rows.Add(RootKind.List, pattern, TerminalKind.ToList);
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(Patterns))]
    public void TheTextOfAClosedChainGrowsWithItsLengthAndNotFaster(
        RootKind root,
        string pattern,
        TerminalKind terminal)
    {
        var shorter = Length(root, pattern, Short, terminal);
        var middle = Length(root, pattern, 2 * Short, terminal);
        var longer = Length(root, pattern, 4 * Short, terminal);

        var step = middle - shorter;
        Assert.True(step > 0);
        Assert.InRange(longer - middle, 1.8 * step, 2.25 * step);
    }

    [Fact]
    public void TheTextOfAGenericChainWithoutASelectGrowsWithItsLengthAndNotFaster()
    {
        int[] lengths =
        [
            .. new[] { Short, 2 * Short, 4 * Short }.Select(links => Emitter
                .Emit(EmitterPlans.Generic(new string('W', links), TerminalKind.ToList)).Render().Length),
        ];

        var step = lengths[1] - lengths[0];
        Assert.InRange(lengths[2] - lengths[1], 1.8 * step, 2.25 * step);
    }

    [Fact]
    public void ANullCheckOverManyCarriersCallsTheReleaseOfTheLastOne()
    {
        var document = Emitter.Emit(EmitterPlans.Build("WWWWWWWW", TerminalKind.CountPredicate)).Render();

        Assert.Equal(4, Count(document, "internal void Release(ref Carrier? slot)"));
        Assert.Equal(3, Count(document, "this._prev!.Release(ref slot);"));
        Assert.Equal(1, Count(document, "Volatile.Write(ref slot, this);"));
    }

    [Fact]
    public void ASkipBehindThreeTakesAnswersAsSystemLinqDoes()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            int[] a = [3, 1, 4, 10, 5, 9, 2, 6];
            int[] counts = [-1, 0, 1, 3, 100, int.MaxValue];
            var log = new System.Text.StringBuilder();
            var left = 0;
            void Enter(string name, object value)
            {
                log.Append(name).Append(value).Append(' ');
                if (--left == 0) throw new InvalidOperationException("boom");
            }

            Func<int, string> s = x => { Enter("s", x); return "" + x; };
            Func<string, int> n = x => { Enter("n", x); return int.Parse(x) + 1; };
            string Show(Func<string> call)
            {
                log.Clear();
                try { return call() + " | " + log; }
                catch (ArgumentNullException e) { return e.GetType().Name + " " + e.ParamName + " | " + log; }
                catch (InvalidOperationException e) { return e.Message + " | " + log; }
            }

            for (var mix = 0; mix < 1296; mix++)
            {
                int t = counts[mix % 6], u = counts[mix / 6 % 6], v = counts[mix / 36 % 6], k = counts[mix / 216];
                foreach (var fail in new[] { 0, 1, 7 })
                {
                    left = fail;
                    Console.WriteLine(Show(() => M.Counted(a, s, n, t, u, v, k)));
                    left = fail;
                    Console.WriteLine(Show(() => M.Listed(a, s, n, t, u, v, k)));
                }
            }

            left = 0;
            Console.WriteLine(Show(() => M.Counted(null!, s, n, 1, 1, 1, 0)));
            Console.WriteLine(Show(() => M.Counted(a, null!, n, 1, 1, 1, 0)));
            Console.WriteLine(Show(() => M.Listed(a, s, null!, 1, 1, 1, 0)));

            static class M
            {
                public static string Counted(
                    int[] a, Func<int, string> s, Func<string, int> n, int t, int u, int v, int k) =>
                    "" + a.Select(s).Take(t).Select(n).Take(u).Select(s).Take(v).Select(n).Skip(k).Count();

                public static string Listed(
                    int[] a, Func<int, string> s, Func<string, int> n, int t, int u, int v, int k) =>
                    string.Join(
                        ",", a.Select(s).Take(t).Select(n).Take(u).Select(s).Take(v).Select(n).Skip(k).ToList());
            }
            """);

        Assert.Equal(18, Parity.InterceptorCount(result));
    }

    private static int Length(RootKind root, string pattern, int links, TerminalKind terminal)
    {
        var chain = string.Concat(Enumerable.Range(0, links).Select(link => pattern[link % pattern.Length]));
        var plan = EmitterPlans.Build(chain, terminal) with { Root = root };
        Assert.True(Emitter.Check(plan).Accepted, chain);
        return Emitter.Emit(plan).Render().Length;
    }

    private static int Count(string document, string text) => document.Split(text).Length - 1;
}

using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StateChangeTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Tasks = "using System.Threading.Tasks;\n";

    private const string Reentered = """
        var a = new List<int>();
        for (var n = 1; n <= 20; n++) a.Add(n);
        var b = new[] { 31, 32, 33 };
        var words = new List<string>();
        foreach (var n in a) words.Add("w" + n);
        for (var round = 0; round < 3; round++)
        {
            Console.WriteLine(string.Join(",", R.Last(a, 2)));
            Console.WriteLine(string.Join(",", R.Held(a, 2)));
            Console.WriteLine(string.Join(",", R.Joined(a, b, 2)));
            Console.WriteLine(string.Join(",", R.Words(words, 2)));
            Console.WriteLine(R.Folded(a, 2));
            try { Console.WriteLine(R.Throwing(a, true).Length); }
            catch (InvalidOperationException) { Console.WriteLine("thrown"); }
            Console.WriteLine(string.Join(",", R.Throwing(a, false)));
            foreach (var limit in new[] { 1, 9, 3, 30, 2 })
            {
                Console.WriteLine(string.Join(",", R.Tail(a, limit)));
                Console.WriteLine(string.Join(",", R.WordTail(words, limit)));
            }
        }

        static class R
        {
            public static int[] Last(List<int> a, int depth) =>
                a.Where(x => depth == 0 || R.Last(a, depth - 1).Length > x % 4).Take(^5..).Select(x => x + depth)
                    .ToArray();

            public static List<int> Held(List<int> a, int depth) =>
                a.Where(x => depth == 0 || R.Held(a, depth - 1).Count > x % 7).Take(2..^3).ToList();

            public static int[] Joined(List<int> a, int[] b, int depth) =>
                a.Where(x => depth == 0 || R.Joined(a, b, depth - 1).Length > x).Concat(b).ToArray();

            public static string[] Words(List<string> a, int depth) =>
                a.Where(x => depth == 0 || R.Words(a, depth - 1).Length > x.Length).Take(^6..)
                    .Select(x => x + depth).ToArray();

            public static int Folded(List<int> a, int depth) =>
                a.Select(x => x + depth).Where(x => depth == 0 || R.Folded(a, depth - 1) % 5 != x % 5)
                    .Aggregate(depth, (t, x) => (t * 31 + x) % 10007);

            public static int[] Throwing(List<int> a, bool fail) =>
                a.Where(x => x != 17 || !fail ? true : throw new InvalidOperationException()).Take(^5..)
                    .Select(x => x * 2).ToArray();

            public static int[] Tail(List<int> a, int limit) => a.Where(x => x > 0).Take(^limit..).ToArray();

            public static string[] WordTail(List<string> a, int limit) =>
                a.Where(x => x.Length > 0).Take(limit..^limit).ToArray();
        }
        """;

    private const string LaterArguments = """
        T.Run("append", l => l.Where(x => x > 1).Append(M.Add(l, 9)).ToArray());
        T.Run("append count", l => l.Append(M.Add(l, 9)).Count());
        T.Run("skip", l => l.Skip(M.Drop(l)).Take(2).ToList());
        T.Run("select skip", l => l.Select(x => x * 2).Skip(M.Drop(l)).First());
        T.Run("concat", l => l.Where(x => x > 1).Concat(M.Fill(new List<int> { 7 })).Count());
        T.Run("concat self", l => l.Concat(M.Fill(l)).ToArray());
        T.Run("contains", l => l.Select(x => x + 1).Contains(M.Add(l, 4)));
        T.Run("element", l => l.Where(x => x > 0).ElementAt(M.Drop(l)));
        T.Run("where", l => l.Where(M.Odd(l)).Select(x => x * 3).Last());
        T.Run("range", l => l.Take(M.Drop(l)..).Sum());
        T.Run("range end", l => l.Where(x => x > 0).Take(^M.Add(l, 2)..).ToList());
        T.Run("seed", l => l.Select(x => x).Aggregate(M.Add(l, 5), (t, x) => t + x));
        T.Run("prepend", l => l.Prepend(M.Add(l, 9)).Where(x => x > 1).Last());
        T.Run("take", l => l.Where(x => x > 1).Take(M.Add(l, 2)).Any());
        T.Run("empty concat", l => M.Empty(l).Skip(1).Concat(M.Fill(l)).ToList());
        T.Run("empty append", l => M.Empty(l).Take(2).Select(x => x).Append(M.Add(l, 3)).ToArray());
        T.Arr("array append", a => a.Where(x => x > 1).Append(M.Set(a)).Sum());
        T.Arr("array skip", a => a.Select(x => x * 2).Skip(M.Set(a)).ToArray());
        T.Arr("array last", a => a.Where(x => x > 1).Take(M.Set(a) + 2).Last());

        static class M
        {
            public static int Add(List<int> l, int value) { l.Add(value); return value; }

            public static int Drop(List<int> l) { l.RemoveAt(0); return 1; }

            public static List<int> Fill(List<int> l) { l.Add(50); l.Add(51); return l; }

            public static List<int> Empty(List<int> l) { l.Clear(); return l; }

            public static Func<int, bool> Odd(List<int> l) { l.Insert(0, 9); return x => x % 2 == 1; }

            public static int Set(int[] a) { a[0] = 40; a[a.Length - 1] = 41; return 1; }
        }

        static class T
        {
            public static void Run(string label, Func<List<int>, object?> go)
            {
                var list = new List<int> { 1, 2, 3, 4 };
                Shown(label, () => go(list), list);
            }

            public static void Arr(string label, Func<int[], object?> go)
            {
                var array = new[] { 1, 2, 3, 4 };
                Shown(label, () => go(array), array);
            }

            private static void Shown(string label, Func<object?> go, IEnumerable<int> source)
            {
                try { Console.WriteLine(label + " = " + Show(go()) + " " + Show(source)); }
                catch (Exception e)
                {
                    Console.WriteLine(label + " ! " + e.GetType().FullName + " " + (e as ArgumentException)?.ParamName);
                }
            }

            private static string Show(object? value) =>
                value is IEnumerable<int> items ? "[" + string.Join(",", items) + "]" : value + string.Empty;
        }
        """;

    private const string Suspended = """
        var list = new List<int> { 1, 2, 3, 4, 5 };
        Console.WriteLine(await F.Awaited(list, 10));
        Console.WriteLine(string.Join(",", F.Yielded(list)));
        Console.WriteLine(string.Join(",", await F.Listed(list, 3)));
        try { Console.WriteLine(await F.Awaited(list, -1)); }
        catch (InvalidOperationException) { Console.WriteLine("failed"); }
        Console.WriteLine(await F.Awaited(list, 20));
        var partial = F.Yielded(list).GetEnumerator();
        partial.MoveNext();
        Console.WriteLine(partial.Current);
        Console.WriteLine(string.Join(",", F.Yielded(list)));
        partial.MoveNext();
        Console.WriteLine(partial.Current);
        var tasks = new Task<int>[8];
        for (var n = 0; n < tasks.Length; n++)
        {
            var seed = n;
            tasks[n] = Task.Run(async () =>
            {
                var total = 0;
                for (var k = 0; k < 200; k++) total += await F.Awaited(new List<int> { seed, k, 3 }, k);
                return total;
            });
        }

        Console.WriteLine(string.Join(",", await Task.WhenAll(tasks)));

        static class F
        {
            public static async Task<int> Awaited(List<int> l, int extra) =>
                l.Where(x => x > 1).Append(await Later(extra)).Select(x => x * 2).Sum();

            public static async Task<int[]> Listed(List<int> l, int count) =>
                l.Select(x => x + 1).Take(await Later(count)).Concat(await Others()).ToArray();

            public static IEnumerable<int> Yielded(List<int> l)
            {
                yield return l.Where(x => x > 1).Count();
                yield return l.Select(x => x + 1).Take(^2..).Sum();
                foreach (var x in l.ToArray())
                {
                    yield return l.Where(y => y >= x).Select(y => y * x).First();
                }
            }

            private static async Task<int> Later(int value)
            {
                await Task.Yield();
                return value < 0 ? throw new InvalidOperationException() : value;
            }

            private static async Task<int[]> Others()
            {
                await Task.Delay(1);
                return new[] { 8, 9 };
            }
        }
        """;

    public static TheoryData<string> Terminals() => [.. StateChangePrograms.Terminals];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void AListOrOperandChangedByALambdaAroundAWrapperARangeOrAnIndexLinkGivesWhatSystemLinqGives(
        string terminal)
    {
        var result = Parity.Intercepted(StateChangePrograms.Source(terminal));

        Assert.Null(result.Failure);
        Assert.True(result.Output.Split('\n').Length > StateChangePrograms.Chains.Length);
    }

    [Fact]
    public void AChainThatRunsItselfFromItsLambdaKeepsItsOwnRingAndBufferAsSystemLinqDoes()
    {
        var result = Parity.Intercepted(Header + Reentered);

        Assert.Null(result.Failure);
        Assert.Contains("thrown", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArgumentOfALaterLinkOrOfTheTerminalThatChangesTheSourceIsSeenAsSystemLinqSeesIt()
    {
        var result = Parity.Intercepted(Header + LaterArguments);

        Assert.Null(result.Failure);
        Assert.Contains("array last = ", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AChainCarriedAcrossAnAwaitOrAYieldAnswersAsSystemLinqDoes()
    {
        var result = Parity.Intercepted(Tasks + Header + Suspended);

        Assert.Null(result.Failure);
        Assert.Contains("failed", result.Output, StringComparison.Ordinal);
    }
}

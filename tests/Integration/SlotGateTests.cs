using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SlotGateTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Reflection;
        using System.Runtime.CompilerServices;
        using System.Threading;
        using System.Threading.Tasks;

        int[] a = { 1, 2, 3, 4, 5 };
        for (var n = 0; n < 3; n++) Console.WriteLine("single " + Sites.Single(a) + " " + Gate());
        Console.WriteLine("nested " + Sites.Nested(a, 3) + " " + Gate());
        Console.WriteLine("thrown " + Sites.Thrown(a) + " " + Gate());
        Console.WriteLine("hopped " + Sites.Hopping(a).GetAwaiter().GetResult() + " " + Gate());
        Console.WriteLine("hopped " + Sites.Hopping(a).GetAwaiter().GetResult() + " " + Gate());
        var answers = Sites.ThrownThenCalled(a, true) + " ";
        for (var n = 0; n < 3; n++) answers += Elsewhere(() => Sites.ThrownThenCalled(a, false)) + " ";
        Console.WriteLine("thrown then others " + answers + Gate());
        answers = Sites.ColdThenOthers(a, x => x + 1) + " ";
        for (var n = 0; n < 3; n++) answers += Elsewhere(() => Sites.ColdThenOthers(a, x => x + 1)) + " ";
        Console.WriteLine("cold then others " + answers + Gate());
        answers = Elsewhere(() => Sites.NestedOnce(a, 1)) + " " + Elsewhere(() => Sites.NestedOnce(a, 1)) + " ";
        Console.WriteLine("nested depth 1 " + answers + Gate());
        answers = Elsewhere(() => Sites.NestedTwice(a, 2)) + " " + Elsewhere(() => Sites.NestedTwice(a, 2)) + " ";
        Console.WriteLine("nested depth 2 " + answers + Gate());
        answers = Elsewhere(() => Sites.NestedThrice(a, 3)) + " " + Elsewhere(() => Sites.NestedThrice(a, 3)) + " ";
        Console.WriteLine("nested depth 3 " + answers + Gate());
        Console.WriteLine("generic " + Sites.Sequential(a, x => x + 1) + " " + Gate());
        var one = Overlapping(make => Sites.Overlap(a, make), () => x => x + 1);
        Console.WriteLine("overlap " + one + " " + Gate());
        var two = Overlapping(make => Sites.Crossing(a, make), () => x => x + 1);
        Console.WriteLine("crossing " + two + " " + Gate());

        static int Elsewhere(Func<int> call)
        {
            var answer = 0;
            var thread = new Thread(() => answer = call());
            thread.Start();
            thread.Join();
            return answer;
        }

        static string Overlapping(Func<Func<Func<int, int>>, int> site, Func<Func<int, int>> plain)
        {
            using var inside = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            var first = 0;
            var holder = new Thread(() => first = site(() =>
            {
                inside.Set();
                release.Wait();
                return x => x + 1;
            }));
            holder.Start();
            inside.Wait();
            var second = site(plain);
            release.Set();
            holder.Join();
            return first + " " + second + " " + site(plain);
        }

        static string Gate()
        {
            var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var open = 0;
            foreach (var type in typeof(Sites).Assembly.GetTypes())
            {
                var closed = type;
                if (type.IsGenericTypeDefinition)
                {
                    var arguments = new Type[type.GetGenericArguments().Length];
                    Array.Fill(arguments, typeof(int));
                    closed = type.MakeGenericType(arguments);
                }

                foreach (var field in closed.GetFields(flags))
                    if (field.Name.StartsWith("s_mark") && (int)field.GetValue(null)! == int.MinValue) open++;
            }

            return "open " + open;
        }

        static class Sites
        {
            public static int Single(int[] a) => a.Where(x => x > 1).Count();

            public static int Nested(int[] a, int depth) => a.Where(x => x > 0).Select(Inner(a, depth)).Sum();

            private static Func<int, int> Inner(int[] a, int depth)
            {
                var more = depth == 0 ? 0 : Nested(a, depth - 1);
                return x => x + more;
            }

            public static int Thrown(int[] a)
            {
                var caught = 0;
                for (var n = 0; n < 4; n++)
                {
                    try { caught += a.Where(x => x > 0).Select(Boom(n)).Sum(); }
                    catch (InvalidOperationException) { caught += 100; }
                }

                return caught;
            }

            private static Func<int, int> Boom(int n) =>
                n % 2 == 0 ? throw new InvalidOperationException() : (x => x + n);

            public static int ThrownThenCalled(int[] a, bool boom)
            {
                try { return a.Where(x => x > 0).Select(Boom(boom ? 0 : 1)).Sum(); }
                catch (InvalidOperationException) { return 100; }
            }

            public static int ColdThenOthers<T>(T[] a, Func<T, int> f) => a.Select(f).Sum();

            public static int NestedOnce(int[] a, int depth) =>
                a.Where(x => x > 0).Select(Within(depth, () => NestedOnce(a, depth - 1))).Sum();

            public static int NestedTwice(int[] a, int depth) =>
                a.Where(x => x > 0).Select(Within(depth, () => NestedTwice(a, depth - 1))).Sum();

            public static int NestedThrice(int[] a, int depth) =>
                a.Where(x => x > 0).Select(Within(depth, () => NestedThrice(a, depth - 1))).Sum();

            private static Func<int, int> Within(int depth, Func<int> call)
            {
                var more = depth == 0 ? 0 : call();
                return x => x + more;
            }

            public static async Task<int> Hopping(int[] a) =>
                a.Where(x => x > 0).Where(await new Onto(x => x > 3)).Count();

            public static int Sequential<T>(T[] a, Func<T, int> f) => a.Select(f).Sum();

            public static int Overlap(int[] a, Func<Func<int, int>> make) =>
                a.Where(x => x > 0).Select(make()).Sum();

            public static int Crossing<T>(T[] a, Func<Func<T, int>> make) =>
                a.Where(x => x != null).Select(make()).Sum();
        }

        readonly struct Onto(Func<int, bool> value) : INotifyCompletion
        {
            public Onto GetAwaiter() => this;

            public bool IsCompleted => false;

            public void OnCompleted(Action continuation) => new Thread(() => continuation()).Start();

            public Func<int, bool> GetResult() => value;
        }
        """;

    [Fact]
    public void TheGateStaysClosedWithoutOverlapAndOpensWhenTwoThreadsHoldTheSameSiteAtOnce()
    {
        var classic = Harness.Classic(Program);

        var generated = Harness.Run(Program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Answers(classic.Output), Answers(generated.Output));
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var closed = lines.Where(line => !line.StartsWith("overlap", StringComparison.Ordinal)
            && !line.StartsWith("crossing", StringComparison.Ordinal)).ToArray();
        Assert.NotEmpty(closed);
        Assert.All(closed, line => Assert.EndsWith("open 0", line));
        Assert.EndsWith("open 1", Assert.Single(lines, line => line.StartsWith("overlap", StringComparison.Ordinal)));
        Assert.EndsWith("open 2", Assert.Single(lines, line => line.StartsWith("crossing", StringComparison.Ordinal)));
    }

    private static string[] Answers(string output) =>
        [.. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line[..line.LastIndexOf(" open", StringComparison.Ordinal)])];
}

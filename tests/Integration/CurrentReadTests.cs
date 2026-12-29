using Xunit;

namespace LinqLite.Integration.Tests;

// Over a collection walked through IEnumerator<T>, Current is read exactly where System.Linq reads it.
public sealed class CurrentReadTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;

        var c = new Four();
        T.Write(() => c.ElementAt(2));
        T.Write(() => c.ElementAtOrDefault(2));
        T.Write(() => c.ElementAtOrDefault(9));
        T.Write(() => c.Select(x => x + 1).ElementAt(2));
        T.Write(() => c.Skip(2).First());
        T.Write(() => c.Skip(2).Any());
        T.Write(() => c.Skip(2).Last());
        T.Write(() => c.Take(3).ElementAt(2));
        T.Write(() => c.Select(x => x + 1).Skip(2).First());
        T.Write(() => c.Skip(1).Sum());
        T.Write(() => c.Skip(1).Take(2).Select(x => x * 2).Sum());
        T.Write(() => c.Skip(1).Where(x => x > 2).First());
        T.Write(() => c.Where(x => x > 1).Skip(1).First());
        T.Write(() => c.Select(x => x + 1).Skip(1).Max());
        T.Write(() => c.Skip(1).Contains(3));
        T.Write(() => c.Single());
        T.Write(() => c.SingleOrDefault());
        T.Write(() => c.Skip(2).Single());
        T.Write(() => c.Skip(3).Single());
        T.Write(() => c.Take(3).Single());
        T.Write(() => c.Take(1).SingleOrDefault());
        T.Write(() => c.Select(x => x + 1).Single());
        T.Write(() => c.Concat(new Four()).Single());
        T.Write(() => c.Concat(new Four()).SingleOrDefault(9));
        T.Write(() => c.Concat(new Four()).LongCount());
        T.Write(() => c.Concat(new Four()).SequenceEqual(new int[1]));

        sealed class Four : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator()
            {
                T.Trace.Append(" g");
                return new Walk();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            private sealed class Walk : IEnumerator<int>
            {
                private int _position;

                public int Current
                {
                    get
                    {
                        T.Trace.Append(" c").Append(_position);
                        return _position;
                    }
                }

                object IEnumerator.Current => Current;

                public bool MoveNext()
                {
                    T.Trace.Append(" m");
                    return ++_position <= 4;
                }

                public void Reset() => throw new NotSupportedException();

                public void Dispose() => T.Trace.Append(" d");
            }
        }

        static class T
        {
            public static readonly StringBuilder Trace = new();

            public static void Write<R>(Func<R> go)
            {
                Trace.Clear();
                string outcome;
                try { outcome = "= " + go(); }
                catch (Exception e) { outcome = "! " + e.GetType().Name; }
                Console.WriteLine(outcome + Trace);
            }
        }
        """;

    private const StringComparison Ordinal = StringComparison.Ordinal;

    [Fact]
    public void AnElementThatIsOnlySteppedOverIsNeverRead() => Parity.Intercepted(Program);

    [Fact]
    public void ACountBehindSkipAndTakeAloneNeverReadsAnElement()
    {
        var program = Program.Replace(
            "var c = new Four();",
            """
            var c = new Four();
            T.Write(() => c.Take(2).Count());
            T.Write(() => c.Take(9).Count());
            T.Write(() => c.Skip(1).Take(2).Count());
            T.Write(() => c.Skip(9).Take(2).Count());
            T.Write(() => c.Take(3).Skip(1).Count());
            T.Write(() => c.Skip(2).Count());
            T.Write(() => c.Take(2).LongCount());
            """,
            StringComparison.Ordinal);
        var run = Harness.Report(program);

        var counted = ReportReader.Chains(run.Report).Where(chain => chain.Chain.EndsWith("Take.Count", Ordinal));
        Assert.All(counted, chain => Assert.Equal("Intercepted", chain.Outcome));
        Assert.Equal(4, counted.Count());
        Parity.AssertIntercepted(Harness.Classic(program), run.Result);
    }

    [Fact]
    public void ACountBehindATakeThatCannotJoinItsSkipReadsAsSystemLinqDoes() => Parity.Intercepted(Program.Replace(
        "var c = new Four();",
        """
        var c = new Four();
        T.Write(() => c.Skip(2).Take(int.MaxValue).Count());
        T.Write(() => c.Skip(1).Take(int.MaxValue).Count());
        T.Write(() => c.Skip(1).Skip(1).Take(int.MaxValue).Count());
        T.Write(() => c.Skip(9).Take(int.MaxValue).Count());
        T.Write(() => c.Skip(2).Take(1).Count());
        """,
        StringComparison.Ordinal));

    [Fact]
    public void EveryOtherTerminalBehindSkipAndTakeReadsAsSystemLinqDoes()
    {
        var program = Program.Replace(
            "var c = new Four();",
            """
            var c = new Four();
            T.Write(() => c.Skip(2).FirstOrDefault());
            T.Write(() => c.Skip(1).LastOrDefault());
            T.Write(() => c.Skip(1).Take(2).ElementAtOrDefault(1));
            T.Write(() => c.Skip(1).Min());
            T.Write(() => c.Skip(1).Average());
            T.Write(() => c.Skip(1).All(x => x > 0));
            T.Write(() => c.Skip(1).Any(x => x > 2));
            T.Write(() => c.Skip(1).Count(x => x > 2));
            T.Write(() => c.Skip(1).First(x => x > 2));
            T.Write(() => c.Skip(1).Last(x => x > 2));
            T.Write(() => c.Skip(1).Single(x => x == 3));
            T.Write(() => c.Skip(3).SingleOrDefault());
            T.Write(() => c.Skip(1).Aggregate((a, x) => a + x));
            T.Write(() => c.Skip(1).Aggregate(10, (a, x) => a + x));
            T.Write(() => string.Join(",", c.Skip(1).Take(2).ToArray()));
            T.Write(() => string.Join(",", c.Skip(2).ToList()));
            T.Write(() => c.Skip(2).ToHashSet().Count);
            T.Write(() => c.Skip(2).ToDictionary(x => x).Count);
            T.Write(() => c.Skip(1).MinBy(x => -x));
            T.Write(() => c.Skip(1).MaxBy(x => -x));
            T.Write(() => c.Skip(2).SequenceEqual(new[] { 3, 4 }));
            """,
            StringComparison.Ordinal);
        var run = Harness.Report(program);

        var behind = ReportReader.Chains(run.Report).Where(chain => chain.Chain.StartsWith("Skip", Ordinal));
        Assert.All(behind, chain => Assert.Equal(("Intercepted", chain.Chain), (chain.Outcome, chain.Chain)));
        Parity.AssertIntercepted(Harness.Classic(program), run.Result);
    }

    // The trace shows where an exception is raised: Single() disposes first, Single(predicate) after it.
    // The programs run in this process, so only what their own thread raises is written.
    [Fact]
    public void ASecondElementIsRefusedOnTheSideOfDisposeThatSystemLinqRefusesIt() => Parity.Intercepted(Program
        .Replace(
            "var c = new Four();",
            """
            var c = new Four();
            var thread = Environment.CurrentManagedThreadId;
            EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> raised = (_, _) =>
            {
                if (Environment.CurrentManagedThreadId == thread) T.Trace.Append(" raised");
            };
            AppDomain.CurrentDomain.FirstChanceException += raised;
            T.Write(() => c.Where(x => x > 1).Single());
            T.Write(() => c.Single(x => x > 1));
            """,
            StringComparison.Ordinal)
        .Replace(
            "sealed class Four : IEnumerable<int>",
            "AppDomain.CurrentDomain.FirstChanceException -= raised;\n\nsealed class Four : IEnumerable<int>",
            StringComparison.Ordinal));
}

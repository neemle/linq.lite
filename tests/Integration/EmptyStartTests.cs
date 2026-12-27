using Xunit;

namespace LinqLite.Integration.Tests;

// The empty array a filter or a cut passes on to Append or Prepend, and the empty array operand of Concat: the chain
// stays in generated code and runs the lambdas System.Linq runs.
public sealed class EmptyStartTests
{
    private const string Started = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var a in new[] { new[] { 1, 2, 3 }, new int[0], new[] { 4 }, new int[0] })
        {
            Row(() => a.Where(x => T.P(x)).Append(7).Count());
            Row(() => a.Where(x => T.P(x)).Append(7).Sum());
            Row(() => a.Select(x => T.F(x)).Prepend(7).Append(8).Sum());
            Row(() => string.Join(",", a.Where(x => T.P(x)).Append(7).ToList()));
            Row(() => string.Join(",", a.Select(x => T.F(x)).Append(7).ToArray()));
            Row(() => a.Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Count());
            Row(() => a.Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Last());
            Row(() => a.Select(x => T.F(x)).Append(7).Select(x => T.F(x)).Any());
            Row(() => a.Where(x => T.P(x)).Append(7).Any());
            Row(() => a.Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Any());
            Row(() => a.Where(x => T.P(x)).Prepend(7).Append(8).Select(x => T.F(x)).Select(x => T.F(x)).Any());
            Row(() => a.Where(x => T.P(x)).Take(a.Length - 1).Prepend(7).Select(x => T.F(x)).Any());
            Row(() => a.Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Where(x => T.P(x)).Any());
            Row(() => a.Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Skip(a.Length - 1).Any());
            Row(() => a.Where(x => T.P(x)).Prepend(7).Skip(a.Length - 1).Select(x => T.F(x)).Any());
            Row(() => a.Where(x => T.P(x)).Prepend(7).Where(x => T.P(x)).FirstOrDefault());
            Row(() => a.Where(x => T.P(x)).Append(7).Append(8).ElementAt(1));
            Row(() => a.Where(x => T.P(x)).Append(7).Contains(7));
            Row(() => a.Where(x => T.P(x)).Append(7).Min());
            Row(() => a.Where(x => T.P(x)).Append(7).Where(x => x > 100).First());
            Row(() => a.Skip(9).Append(7).Count());
            Row(() => a.Skip(1).Append(7).Sum());
            Row(() => a.Take(0).Prepend(7).Append(8).Sum());
            Row(() => a.Take(a.Length).Append(7).Last());
            Row(() => a.Where(x => T.P(x)).Skip(1).Append(7).Sum());
            Row(() => a.Skip(1).Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Sum());
            Row(() => a.Where(x => T.P(x)).Append(7).ToList().Capacity);
            Row(() => a.Where(x => T.P(x)).Prepend(7).Append(8).ToList().Capacity);
            Row(() => a.Where((x, i) => x > i).Append(7).ToList().Capacity);
            Row(() => a.Select((x, i) => x).Prepend(7).ToList().Capacity);
            Row(() => a.Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Append(8).ToList().Capacity);
            Row(() => a.Where(x => T.P(x)).Prepend(7).Select(x => T.F(x)).Prepend(8).ToList().Capacity);
            Row(() => a.Where(x => T.P(x)).Append(7).Select(x => T.F(x)).Append(8).Append(9).Append(10).Append(11)
                .ToList().Capacity);
            Row(() => Generic(a, x => T.P(x), x => T.F(x), 7));
        }

        static int Generic<TItem>(TItem[] source, Func<TItem, bool> keep, Func<TItem, TItem> map, TItem item) =>
            source.Where(keep).Append(item).Select(map).Append(item).ToList().Capacity;

        static void Row(Func<object> go)
        {
            for (var round = 0; round < 2; round++)
            {
                try { Console.Write(go()); }
                catch (Exception e) { Console.Write(e.GetType().Name); }
                Console.WriteLine(" " + T.Taken());
            }
        }

        static class T
        {
            private static string s_calls = "";
            public static bool P(int x) { s_calls += "p" + x; return x > 1; }
            public static int F(int x) { s_calls += "f" + x; return x * 2; }
            public static string Taken() { var calls = s_calls; s_calls = ""; return calls; }
        }
        """;

    private const string Walked = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] none = new int[0];
        foreach (var a in new[] { new[] { 1, 2, 3 }, new int[0] })
        {
            Row(() => a.Select(x => T.F(x)).Concat(none).Sum());
            Row(() => a.Select(x => T.F(x)).Concat(none).Min());
            Row(() => a.Where(x => T.P(x)).Concat(none).Max());
            Row(() => a.Where(x => T.P(x)).Concat(none).Concat(a).Aggregate((s, x) => s * 10 + x));
            Row(() => a.Concat(none).Select(x => T.F(x)).Aggregate(5, (s, x) => s * 10 + x));
            Row(() => none.Concat(a).Select(x => T.F(x)).Sum());
            Row(() => a.Concat(none).Where(x => T.P(x)).Count(x => T.P(x)));
            Row(() => a.Concat(none).Select(x => T.F(x)).Any(x => T.P(x)));
            Row(() => a.Select(x => T.F(x)).Concat(none).All(x => T.P(x)));
            Row(() => a.Concat(none).Select(x => T.F(x)).First(x => T.P(x)));
            Row(() => a.Select(x => T.F(x)).Concat(none).FirstOrDefault(x => x > 100));
            Row(() => a.Concat(none).Where(x => T.P(x)).Single(x => x == 2));
            Row(() => a.Concat(none).Where(x => T.P(x)).SingleOrDefault(x => x > 100));
            Row(() => a.Select(x => T.F(x)).Concat(none).Count());
            Row(() => a.Where(x => T.P(x)).Concat(none).Count());
            Row(() => a.Select(x => T.F(x)).Concat(none).Any());
            Row(() => a.Where(x => T.P(x)).Concat(none).First());
            Row(() => a.Concat(none).Select(x => T.F(x)).FirstOrDefault());
            Row(() => a.Where(x => T.P(x)).Concat(none).Last());
            Row(() => a.Concat(none).Select(x => T.F(x)).LastOrDefault());
            Row(() => a.Where(x => T.P(x)).Concat(none).ElementAt(1));
            Row(() => a.Select(x => T.F(x)).Concat(none).ElementAtOrDefault(1));
            Row(() => a.Select(x => T.F(x)).Concat(none).Contains(4));
            Row(() => a.Where(x => T.P(x)).Concat(none).Single());
            Row(() => a.Select(x => T.F(x)).Concat(none).SingleOrDefault());
            Row(() => string.Join(",", a.Where(x => T.P(x)).Concat(none).ToList()));
            Row(() => string.Join(",", a.Select(x => T.F(x)).Concat(none).ToArray()));
            Row(() => string.Join(",", a.Select(x => T.F(x)).Concat(none).ToList()));
            Row(() => string.Join(",", a.Skip(1).Select(x => T.F(x)).Concat(none).ToArray()));
            Row(() => string.Join(",", a.Take(2).Select(x => T.F(x)).Concat(none).ToList()));
            Row(() => a.Skip(1).Select(x => T.F(x)).Concat(none).Count());
            Row(() => none.Concat(a).Where(x => T.P(x)).First(x => x > 0));
            Row(() => a.Where(x => T.P(x)).Concat(none).Last(x => T.P(x)));
            Row(() => a.Select(x => T.F(x)).Concat(none).LastOrDefault(x => x > 100));
        }

        static void Row(Func<object> go)
        {
            for (var round = 0; round < 2; round++)
            {
                try { Console.Write(go()); }
                catch (Exception e) { Console.Write(e.GetType().Name); }
                Console.WriteLine(" " + T.Taken());
            }
        }

        static class T
        {
            private static string s_calls = "";
            public static bool P(int x) { s_calls += "p" + x; return x > 1; }
            public static int F(int x) { s_calls += "f" + x; return x * 2; }
            public static string Taken() { var calls = s_calls; s_calls = ""; return calls; }
        }
        """;

    [Fact]
    public void AnItemBehindAnEmptyArrayAnswersAsSystemLinqDoes() =>
        Parity.Intercepted(Started, left: ["Where.Append.Select.Append.ToList LinkOutsideUnitTable"]);

    [Fact]
    public void AnEmptyArrayOperandUnderAWalkingTerminalAnswersAsSystemLinqDoes() => Parity.Intercepted(Walked);
}

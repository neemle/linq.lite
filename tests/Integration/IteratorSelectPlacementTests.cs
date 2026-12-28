// Provenance: LINQ-252, FULL, round 2.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IteratorSelectPlacementTests
{
    [Theory]
    [InlineData("new int[] { 1, 2, 3 }")]
    [InlineData("new System.Collections.Generic.List<int> { 1, 2, 3 }")]
    public void ASecondTrailingSelectCannotHideTheFirstSelectorsPlacement(
        string source)
    {
        var program = """
            using System;
            using System.Linq;
            using System.Text;

            foreach (var a in new[] { 0, int.MinValue, -1, 1, int.MaxValue })
            foreach (var b in new[] { 1, 0, -1, int.MinValue, int.MaxValue })
            foreach (var mode in new[] { 0, 1, 2 })
            {
                var xs = SOURCE;
                var trace = new StringBuilder();
                int calls = 0;

                bool P(int x)
                {
                    trace.Append(" p").Append(x);
                    return true;
                }

                int F(int x)
                {
                    trace.Append(" f").Append(x);
                    return x;
                }

                int G(int x)
                {
                    trace.Append(" g").Append(x);

                    if (x == 1 && mode == 1)
                        throw new FormatException();

                    if (x == 1 && mode == 2)
                        xs[1] = 99;

                    return ++calls;
                }

                int H(int x)
                {
                    trace.Append(" h").Append(x);
                    return x;
                }

                bool Q(int x)
                {
                    trace.Append(" q").Append(x);
                    return x == 1;
                }

                string outcome;
                try
                {
                    int result = xs.Where(P).Select(F)
                        .Skip(a).Select(G)
                        .Skip(b).Select(H)
                        .Where(Q).Count();

                    outcome = "= " + result;
                }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().Name;
                }

                Console.WriteLine(
                    $"{a},{b},{mode} {outcome} calls={calls} second={xs[1]}{trace}");
            }
            """.Replace("SOURCE", source);

        Parity.Intercepted(program, chains:
        [
            "xs.Where(P).Select(F).Skip(a).Select(G).Skip(b).Select(H).Where(Q).Count()"
        ]);
    }
}

using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OneElementTupleTests
{
    private const string Program = """
        #pragma warning disable CS0612
        using System;
        using System.Collections.Generic;
        using System.Linq;

        C.Run();

        static class C
        {
            private struct P
            {
                public int V;
            }

            [Obsolete]
            private struct Old
            {
                public int V;
            }

            public static void Run()
            {
                var one = ValueTuple.Create(new P { V = 1 });
                ValueTuple<P>[] plain = [one, ValueTuple.Create(new P { V = -1 })];
                ValueTuple<P>[][] arrays = [plain, []];
                List<ValueTuple<P>>[] lists = [[one], []];
                ValueTuple<P>?[] lifted = [one, null];
                (int Key, ValueTuple<P> Value)[] pairs = [(1, one), (-1, one)];
                ValueTuple<F>[] local = [ValueTuple.Create(new F { V = 1 })];
                ValueTuple<dynamic>[] loose = [ValueTuple.Create<dynamic>(1), ValueTuple.Create<dynamic>(null!)];
                ValueTuple<Old>[] old = [ValueTuple.Create(new Old { V = 1 })];
                int[] numbers = [1, -2, 3];

                Console.WriteLine(plain.Where(x => x.Item1.V > 0).Count());
                Console.WriteLine(arrays.Where(x => x.Length > 0).Count());
                Console.WriteLine(lists.Where(x => x.Count > 0).Count());
                Console.WriteLine(lifted.Where(x => x.HasValue).Count());
                Console.WriteLine(pairs.Where(x => x.Key > 0).Count());
                Console.WriteLine(local.Where(x => x.Item1.V > 0).Count());
                Console.WriteLine(loose.Where(x => x.Item1 != null).Count());
                Console.WriteLine(old.Where(x => x.Item1.V > 0).Count());
                Console.WriteLine(numbers.Select(x => ValueTuple.Create(new { x })).Count());
                Console.WriteLine(numbers.Where(x => x > 0).Count());
            }
        }

        file struct F
        {
            public int V;
        }
        """;

    private const int Chains = 10;

    [Fact]
    public void AChainOverAOneElementTupleOfACarriedTypeBuildsAndAnswersAsSystemLinq()
    {
        var run = Harness.Run(Program);

        AssertBuilt(run);
        Assert.Equal(Harness.Classic(Program).Output, run.Output);
    }

    [Fact]
    public void WithTheReportOnEveryChainIsReportedAndTheHealthyOneIsIntercepted()
    {
        var run = Harness.Report(Program);

        AssertBuilt(run.Result);
        var chains = ReportReader.Chains(run.Report);
        Assert.Equal(Chains, chains.Length);
        var healthy = Program.IndexOf("numbers.Where", StringComparison.Ordinal);
        Assert.Equal(ReportDescriptors.InterceptedId, chains.Single(chain => chain.Start == healthy).Id);
    }

    // A refused chain runs System.Linq on both sides, so what the comparisons measure must be named as intercepted.
    [Theory]
    [InlineData("plain.Where")]
    [InlineData("arrays.Where")]
    [InlineData("lists.Where")]
    public void AChainOverAOneElementTupleOfAPrivateTypeIsIntercepted(string start)
    {
        var chains = ReportReader.Chains(Harness.Report(Program).Report);

        var at = Program.IndexOf(start, StringComparison.Ordinal);
        Assert.Equal(ReportDescriptors.InterceptedId, chains.Single(chain => chain.Start == at).Id);
    }

    private static void AssertBuilt(HarnessResult run)
    {
        Assert.DoesNotContain(run.Diagnostics,
            one => one.Id == "CS8785" || one.Severity == DiagnosticSeverity.Error);
        Assert.Null(run.Failure);
    }
}

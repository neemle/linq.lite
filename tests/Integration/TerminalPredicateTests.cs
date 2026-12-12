using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TerminalPredicateTests
{
    private static readonly string[] Roots = ["int[]", "List<int>"];

    private static readonly int[] Lengths = [0, 1, 5, 8];

    public static TheoryData<string, string, int> Cases
    {
        get
        {
            var data = new TheoryData<string, string, int>();
            foreach (var root in Roots)
            {
                foreach (var (name, _, _) in TerminalPredicatePrograms.Chains)
                {
                    foreach (var length in Lengths)
                    {
                        data.Add(root, name, length);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void CountWithAPredicatePrintsWhatSystemLinqPrintsAndRunsEveryLambdaInTheSameOrder(
        string root,
        string name,
        int length)
    {
        var (_, chain, links) = TerminalPredicatePrograms.Chains.Single(entry => entry.Name == name);
        var value = TerminalPredicatePrograms.Value(root, length);

        var result = Parity.Intercepted(TerminalPredicatePrograms.Source(root, value, chain, "Count"));

        Assert.Null(result.Failure);
        Assert.Single(result.GeneratedSources);
        Assert.Equal(links, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("int[]")]
    [InlineData("List<int>")]
    public void ReportListsTheChainWithItsPredicateTerminalAsInterceptedOnce(string root)
    {
        var value = TerminalPredicatePrograms.Value(root, 5);
        var source = TerminalPredicatePrograms.Source(root, value, "a.Where(T.P).Select(T.F).TERMINAL(T.R)", "Count");

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Equal("Where.Select.Count", chain.Chain);
    }

    [Theory]
    [InlineData("int[]")]
    [InlineData("List<int>")]
    public void ThePredicateIsAParameterOfTheTerminalInterceptorAndNeverStoredInTheCarrier(string root)
    {
        var value = TerminalPredicatePrograms.Value(root, 5);
        var source = TerminalPredicatePrograms.Source(root, value, "a.Where(T.P).Select(T.F).TERMINAL(T.R)", "Count");

        var text = Assert.Single(Harness.Run(source).GeneratedSources);

        const string Signature =
            "CountPredicate2(this IEnumerable<int> source, global::System.Func<int, bool> predicate)";
        Assert.Contains(Signature, text, StringComparison.Ordinal);
        Assert.DoesNotContain("_predicate", text, StringComparison.Ordinal);
        Assert.DoesNotContain("_count", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AListThatTheTerminalPredicateGrowsFailsOnTheNextElementLikeSystemLinq()
    {
        const string Grow = "Func<int, bool> grow = x => { a.Add(x); return true; };\n";
        var source = TerminalPredicatePrograms.Source(
            "List<int>",
            "new() { 1, 2, 3 }",
            "a.Where(T.Q).TERMINAL(grow)",
            "Count",
            Grow);

        var result = Parity.Intercepted(source);

        Assert.Equal("InvalidOperationException", result.Failure?.Type.Split('.')[^1]);
    }

    [Theory]
    [InlineData("int[]")]
    [InlineData("List<int>")]
    public void AThrowingTerminalPredicateIsSeenOnTheFirstAndOnALaterElementAndTheSiteWorksAgain(string root)
    {
        var program = ReleaseProgram(root, "x => x == THROWAT ? throw new InvalidOperationException() : x > 1");

        foreach (var at in new[] { 1, 3 })
        {
            var number = at.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var source = program.Replace("THROWAT", number, StringComparison.Ordinal);

            var result = Parity.Intercepted(source);

            Assert.Null(result.Failure);
            Assert.Contains("IOE", result.Output, StringComparison.Ordinal);
            Assert.EndsWith("again 1" + Environment.NewLine, result.Output, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("int[]", "x => x == 1 ? throw new InvalidOperationException() : x > 1")]
    [InlineData("int[]", "x => x == 3 ? throw new InvalidOperationException() : x > 1")]
    [InlineData("List<int>", "x => x == 1 ? throw new InvalidOperationException() : x > 1")]
    [InlineData("List<int>", "x => x == 3 ? throw new InvalidOperationException() : x > 1")]
    [InlineData("int[]", "(Func<int, bool>)null!")]
    [InlineData("List<int>", "(Func<int, bool>)null!")]
    public void AfterAThrowFromTheTerminalPredicateTheNextCallOfTheSiteAllocatesNothing(string root, string predicate)
    {
        var source = AllocationProgram(root, predicate);

        var on = ThrowCosts.Of(Harness.Run(source));

        Assert.Equal(0, on.AfterThrow);
        Assert.Equal(0, on.WorstAfterThrow);
        Assert.Equal(0, on.Second);
        Assert.Equal(0, on.WorstSecond);
    }

    [Theory]
    [InlineData("int[]", "(Func<int, bool>)null!")]
    [InlineData("List<int>", "(Func<int, bool>)null!")]
    [InlineData("int[]", "x => throw new InvalidOperationException()")]
    [InlineData("List<int>", "x => throw new InvalidOperationException()")]
    public void AfterAThrowFromTheTerminalPredicateTheCarrierIsInItsFreeSlotWithNoReferenceKept(
        string root,
        string predicate)
    {
        var result = Harness.Run(CarrierProbe(root, predicate));

        Assert.Null(result.Failure);
        Assert.Equal(
            string.Concat(new[] { "caught", "slot True", "_select1 True", "_source True", "_where0 True" }
                .Select(line => line + Environment.NewLine)),
            result.Output);
    }

    [Theory]
    [InlineData("enable")]
    [InlineData("disable")]
    public void TheGeneratedCodeOfThePredicateTerminalsBuildsWithoutAWarningWithNullableAnnotationsOnAndOff(
        string nullable)
    {
        const string Program = """
            int[] a = [1, 2, 3, 4, 5];
            List<int> b = [1, 2, 3, 4, 5];
            Console.WriteLine(a.Where(x => x > 1).Select(x => x * 2).Count(x => x > 4));
            Console.WriteLine(b.Select(x => x * 2).Count(x => x > 4));
            Func<int, bool> big = x => x > 2;
            Console.WriteLine(a.Where(IsOdd).Count(big));

            static bool IsOdd(int x) => x % 2 == 1;
            """;

        var result = ConsumerBuild.Run(Program, "-p:Nullable=" + nullable);

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("0 Warning(s)", result.BuildLog, StringComparison.Ordinal);
        Assert.Equal("3" + Environment.NewLine + "3" + Environment.NewLine + "2" + Environment.NewLine, result.Output);
    }

    private static string ReleaseProgram(string root, string predicate) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + root + " a = " + TerminalPredicatePrograms.Value(root, 5) + ";\n"
        + "for (var i = 0; i < 2; i++)\n{\n"
        + "    try { Console.WriteLine(Site(a)); }\n"
        + "    catch (InvalidOperationException) { Console.WriteLine(\"IOE\"); }\n}\n\n"
        + "Console.WriteLine(\"again \" + a.Where(x => x > 3).Count(x => x > 4));\n\n"
        + "static int Site(" + root + " a) => a.Where(x => x > 0).Select(x => x).Count(" + predicate + ");\n";

    private static string AllocationProgram(string root, string predicate) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + root + " a = " + TerminalPredicatePrograms.Value(root, 8) + ";\n"
        + "for (var i = 0; i < 500; i++) Next(a);\n"
        + "for (var i = 0; i < 200; i++) Cycle(a);\n"
        + "for (var i = 0; i < 500; i++) Next(a);\n"
        + "long cycles = 0, afterThrow = 0, second = 0, worstAfter = 0, worstSecond = 0;\n"
        + "const int rounds = 1000;\n"
        + "for (var i = 0; i < rounds; i++)\n{\n"
        + "    var start = GC.GetAllocatedBytesForCurrentThread();\n    Cycle(a);\n"
        + "    var mid = GC.GetAllocatedBytesForCurrentThread();\n    Next(a);\n"
        + "    var next = GC.GetAllocatedBytesForCurrentThread();\n    Next(a);\n"
        + "    var end = GC.GetAllocatedBytesForCurrentThread();\n"
        + "    cycles += mid - start;\n    afterThrow += next - mid;\n    second += end - next;\n"
        + "    worstAfter = Math.Max(worstAfter, next - mid);\n"
        + "    worstSecond = Math.Max(worstSecond, end - next);\n}\n\n"
        + "long[] line = [cycles / rounds, afterThrow / rounds, second / rounds, worstAfter, worstSecond];\n"
        + "Console.WriteLine(string.Join(\" \", line));\n\n"
        + "static int Next(" + root + " a) => a.Where(x => x > 0).Select(x => x * 2).Count(x => x > 4);\n\n"
        + "static void Cycle(" + root + " a)\n{\n    try\n    {\n"
        + "        a.Where(x => x > 0).Select(x => x * 2).Count(" + predicate + ");\n"
        + "    }\n    catch (Exception)\n    {\n    }\n}\n";

    private static string CarrierProbe(string root, string predicate) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Reflection;\n\n"
        + root + " a = " + TerminalPredicatePrograms.Value(root, 5) + ";\n"
        + "try { Console.WriteLine(a.Where(x => x > 0).Select(x => x * 2).Count(" + predicate + ")); }\n"
        + "catch (Exception) { Console.WriteLine(\"caught\"); }\n"
        + "var carrier = typeof(Program).Assembly.GetTypes().Single(t => t.Name.EndsWith(\"Carrier\"));\n"
        + "var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;\n"
        + "var slot = carrier.GetField(\"t_free\", flags)!.GetValue(null);\n"
        + "Console.WriteLine(\"slot \" + (slot is not null));\n"
        + "if (slot is not null) foreach (var f in carrier.GetFields(BindingFlags.Instance | BindingFlags.Public"
        + " | BindingFlags.NonPublic).OrderBy(f => f.Name))\n"
        + "    Console.WriteLine(f.Name + \" \" + (f.GetValue(slot) is null));\n";
}

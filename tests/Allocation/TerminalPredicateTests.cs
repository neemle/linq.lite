using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TerminalPredicateTests
{
    private static readonly string[] Roots = ["int[]", "List<int>"];

    private static readonly int[] Lengths = [0, 1, 5, 8];

    private static readonly string[] Terminals = ["Count", "Any", "All"];

    public static TheoryData<string, string, string, int> Cases
    {
        get
        {
            var data = new TheoryData<string, string, string, int>();
            foreach (var root in Roots)
            {
                foreach (var terminal in Terminals)
                {
                    foreach (var (name, _, _) in TerminalPredicatePrograms.Chains)
                    {
                        foreach (var length in Lengths)
                        {
                            data.Add(root, terminal, name, length);
                        }
                    }
                }
            }

            return data;
        }
    }

    public static TheoryData<string, string> RootsAndTerminals
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var root in Roots)
            {
                foreach (var terminal in Terminals)
                {
                    data.Add(root, terminal);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void APredicateTerminalPrintsWhatSystemLinqPrintsAndRunsEveryLambdaInTheSameOrder(
        string root,
        string terminal,
        string name,
        int length)
    {
        var (_, chain, links) = TerminalPredicatePrograms.Chains.Single(entry => entry.Name == name);
        var value = TerminalPredicatePrograms.Value(root, length);

        var result = Parity.Intercepted(TerminalPredicatePrograms.Source(root, value, chain, terminal));

        Assert.Null(result.Failure);
        Assert.Single(result.GeneratedSources);
        Assert.Equal(links, Parity.InterceptorCount(result));
    }

    [Theory]
    [MemberData(nameof(RootsAndTerminals))]
    public void ReportListsTheChainWithItsPredicateTerminalAsInterceptedOnce(string root, string terminal)
    {
        var value = TerminalPredicatePrograms.Value(root, 5);
        var source = TerminalPredicatePrograms.Source(root, value, "a.Where(T.P).Select(T.F).TERMINAL(T.R)", terminal);

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Equal("Where.Select." + terminal, chain.Chain);
    }

    [Theory]
    [MemberData(nameof(RootsAndTerminals))]
    public void ThePredicateIsAParameterOfTheTerminalInterceptorAndNeverStoredInTheCarrier(string root, string terminal)
    {
        var value = TerminalPredicatePrograms.Value(root, 5);
        var source = TerminalPredicatePrograms.Source(root, value, "a.Where(T.P).Select(T.F).TERMINAL(T.R)", terminal);

        var text = Assert.Single(Harness.Run(source).GeneratedSources);

        var returns = terminal == "Count" ? "int" : "bool";
        var signature = returns + " " + terminal + "Predicate2_0(this IEnumerable<int> source, "
            + "global::System.Func<int, bool> predicate)";
        Assert.Contains(signature, text, StringComparison.Ordinal);
        Assert.DoesNotContain("_predicate", text, StringComparison.Ordinal);
        Assert.DoesNotContain("_count", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("int[]")]
    [InlineData("List<int>")]
    public void CountWithAPredicateAddsWithTheCheckedArithmeticOfTheReference(string root)
    {
        var value = TerminalPredicatePrograms.Value(root, 5);
        var source = TerminalPredicatePrograms.Source(root, value, "a.Where(T.P).Select(T.F).TERMINAL(T.R)", "Count");

        var text = Assert.Single(Harness.Run(source).GeneratedSources);

        Assert.Contains("countPredicate = checked(countPredicate + 1);", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Count")]
    [InlineData("Any")]
    [InlineData("All")]
    public void AListThatTheTerminalPredicateGrowsFailsOnTheNextElementLikeSystemLinq(string terminal)
    {
        var answer = terminal == "Any" ? "false" : "true";
        var grow = "Func<int, bool> grow = x => { a.Add(x); return " + answer + "; };\n";
        var source = TerminalPredicatePrograms.Source(
            "List<int>",
            "new() { 1, 2, 3 }",
            "a.Where(T.Q).TERMINAL(grow)",
            terminal,
            grow);

        var result = Parity.Intercepted(source);

        Assert.Equal("InvalidOperationException", result.Failure?.Type.Split('.')[^1]);
    }

    [Theory]
    [MemberData(nameof(RootsAndTerminals))]
    public void AThrowingTerminalPredicateIsSeenOnTheFirstAndOnALaterElementAndTheSiteWorksAgain(
        string root,
        string terminal)
    {
        var rest = Rest(terminal);
        var throwing = "x => x == THROWAT ? throw new InvalidOperationException() : " + rest;
        var program = ReleaseProgram(root, terminal, throwing);

        foreach (var at in new[] { 2, 6 })
        {
            var number = at.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var source = program.Replace("THROWAT", number, StringComparison.Ordinal);

            var result = Parity.Intercepted(source);

            Assert.Null(result.Failure);
            Assert.Contains("IOE", result.Output, StringComparison.Ordinal);
            Assert.Contains("again ", result.Output, StringComparison.Ordinal);
        }
    }

    public static TheoryData<string, string, string> Throws
    {
        get
        {
            var data = new TheoryData<string, string, string>();
            foreach (var root in Roots)
            {
                foreach (var terminal in Terminals)
                {
                    var throwing = "x => x == AT ? throw new InvalidOperationException() : " + Rest(terminal);
                    data.Add(root, terminal, throwing.Replace("AT", "2", StringComparison.Ordinal));
                    data.Add(root, terminal, throwing.Replace("AT", "6", StringComparison.Ordinal));
                    data.Add(root, terminal, "(Func<int, bool>)null!");
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Throws))]
    public void AfterAThrowFromTheTerminalPredicateTheNextCallOfTheSiteAllocatesNothing(
        string root,
        string terminal,
        string predicate)
    {
        var source = AllocationProgram(root, terminal, predicate);

        var on = ThrowCosts.Of(Harness.Run(source));

        Assert.Equal(0, on.AfterThrow);
        Assert.Equal(0, on.WorstAfterThrow);
        Assert.Equal(0, on.Second);
        Assert.Equal(0, on.WorstSecond);
    }

    [Theory]
    [MemberData(nameof(RootsAndTerminals))]
    public void AfterANullTerminalPredicateTheCarrierIsInItsFreeSlotWithNoReferenceKept(string root, string terminal)
    {
        var result = Harness.Run(CarrierProbe(root, terminal, "(Func<int, bool>)null!"));

        Assert.Null(result.Failure);
        Assert.Equal(Probed, result.Output);
    }

    [Theory]
    [MemberData(nameof(RootsAndTerminals))]
    public void AfterAThrowingTerminalPredicateTheCarrierIsInItsFreeSlotWithNoReferenceKept(
        string root,
        string terminal)
    {
        var result = Harness.Run(CarrierProbe(root, terminal, "x => throw new InvalidOperationException()"));

        Assert.Null(result.Failure);
        Assert.Equal(Probed, result.Output);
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
            Console.WriteLine(a.Where(x => x > 1).Any(x => x > 4));
            Console.WriteLine(b.Select(x => x * 2).Any(big));
            Console.WriteLine(a.Where(IsOdd).All(big));
            Console.WriteLine(b.Select(x => x + 1).All(x => x > 1));

            static bool IsOdd(int x) => x % 2 == 1;
            """;

        var result = ConsumerBuild.Run(Program, "-p:Nullable=" + nullable);

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("0 Warning(s)", result.BuildLog, StringComparison.Ordinal);
        var expected = new[] { "3", "3", "2", "True", "True", "False", "True" };
        Assert.Equal(string.Concat(expected.Select(line => line + Environment.NewLine)), result.Output);
    }

    private static readonly string Probed = string.Concat(
        new[] { "caught", "slot True", "_select1 True", "_source True", "_where0 True" }
            .Select(line => line + Environment.NewLine));

    private static string Rest(string terminal) => terminal switch
    {
        "Any" => "x > 10",
        "All" => "x > 0",
        _ => "x > 1",
    };

    private static string AsInt(string terminal, string call) =>
        terminal == "Count" ? call : "(" + call + ") ? 1 : 0";

    private static string Site(string terminal, string predicate) =>
        "a.Where(x => x > 0).Select(x => x * 2)." + terminal + "(" + predicate + ")";

    private static string ReleaseProgram(string root, string terminal, string predicate) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + root + " a = " + TerminalPredicatePrograms.Value(root, 5) + ";\n"
        + "for (var i = 0; i < 2; i++)\n{\n"
        + "    try { Console.WriteLine(Site(a)); }\n"
        + "    catch (InvalidOperationException) { Console.WriteLine(\"IOE\"); }\n}\n\n"
        + "Console.WriteLine(\"again \" + a.Where(x => x > 3)." + terminal + "(x => x > 4));\n\n"
        + "static object Site(" + root + " a) => " + Site(terminal, predicate) + ";\n";

    private static string AllocationProgram(string root, string terminal, string predicate) =>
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
        + "static int Next(" + root + " a) => " + AsInt(terminal, Site(terminal, "x => x > 4")) + ";\n\n"
        + "static void Cycle(" + root + " a)\n{\n    try\n    {\n"
        + "        " + Site(terminal, predicate) + ";\n"
        + "    }\n    catch (Exception)\n    {\n    }\n}\n";

    private static string CarrierProbe(string root, string terminal, string predicate) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Reflection;\n\n"
        + root + " a = " + TerminalPredicatePrograms.Value(root, 5) + ";\n"
        + "try { Console.WriteLine(" + Site(terminal, predicate) + "); }\n"
        + "catch (Exception) { Console.WriteLine(\"caught\"); }\n"
        + "var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;\n"
        + "var free = typeof(Program).Assembly.GetTypes().SelectMany(t => t.GetFields(flags)).Single(f =>\n"
        + "    f.Name.StartsWith(\"s_free\") && f.Name.EndsWith(\"\" + (Environment.CurrentManagedThreadId & 7))\n"
        + "    && f.FieldType.Name.EndsWith(\"Carrier\"));\n"
        + "var carrier = free.FieldType;\n"
        + "var slot = free.GetValue(null);\n"
        + "Console.WriteLine(\"slot \" + (slot is not null));\n"
        + "if (slot is not null) foreach (var f in carrier.GetFields(BindingFlags.Instance | BindingFlags.Public"
        + " | BindingFlags.NonPublic).OrderBy(f => f.Name))\n"
        + "    Console.WriteLine(f.Name + \" \" + (f.GetValue(slot) is null));\n";
}

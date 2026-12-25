using System.Text;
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

        var result = AllocationConsumer.Run(Program, "-p:Nullable=" + nullable);

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("0 Warning(s)", result.BuildLog, StringComparison.Ordinal);
        var expected = new[] { "3", "3", "2", "True", "True", "False", "True" };
        Assert.Equal(string.Concat(expected.Select(line => line + Environment.NewLine)), result.Output);
    }

    // One chain per partition state: the steady call allocates nothing, a throwing one no more than System.Linq.
    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void APredicateTerminalOverAPartitionAllocatesNothingAndItsThrowNoMoreThanSystemLinq(
        string configuration,
        string tiering)
    {
        var result = AllocationConsumer.Run(PartitionProgram(), configuration, tiering);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(2 * Partitions.Length * Measurable.Length * 2, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[6], row[5]));
        var over = rows.Where(row => row[1] != "0" || row[4] != "0" || long.Parse(row[2]) > long.Parse(row[3]))
            .Select(row => string.Join('|', row))
            .ToList();
        Assert.True(over.Count == 0, over.Count + " rows: " + string.Join(Environment.NewLine, over.Take(20)));
    }

    private static readonly (string State, string[] Links)[] Partitions =
    [
        ("window", ["Skip:2", "Take:5"]),
        ("select-window", ["Select:x => x + 1", "Skip:2", "Take:5"]),
        ("window-where", ["Skip:2", "Take:5", "Where:x => x > 2"]),
        ("window-where-select", ["Skip:2", "Take:5", "Where:x => x > 2", "Select:x => x + 1"]),
        ("skip-take", ["Where:x => x > 2", "Skip:1"]),
        ("bounded-skip-take", ["Where:x => x > 2", "Skip:1", "Take:3"]),
        ("select-skip-take", ["Where:x => x > 2", "Select:x => x + 1", "Skip:1", "Take:3"]),
        ("skip-take-where", ["Where:x => x > 2", "Skip:1", "Where:x => x > 3"]),
        ("dead-skip", ["Where:x => x > 2", "Skip:0"]),
        ("collapsed", ["Where:x => x > 2", "Take:0"]),
        ("two-partitions", ["Where:x => x > 1", "Skip:1", "Where:x => x > 2", "Take:3"]),
        ("iterator-select", ["Where:x => x > 2", "Skip:1", "Select:x => x + 1"]),
    ];

    // The forms that answer for every partition; a form that raises on no match has its rows in the window program.
    private static readonly string[] Measurable =
        [.. Terminals, "FirstOrDefault", "LastOrDefault", "SingleOrDefault"];

    private const string Measured = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Data
        {
            public static readonly int[] Array = { 3, 1, 4, 1, 5, 9, 2, 6 };
            public static readonly List<int> List = new(Array);
        }

        static class Cost
        {
            public static void Row(string name, Func<object?> fused, Func<object?> raising, Func<object?> linq)
            {
                var (steady, _) = Of(fused, null);
                var (thrown, outcome) = Of(raising, null);
                var (limit, expected) = Of(linq, null);
                var (next, _) = Of(fused, raising);
                Console.WriteLine(string.Join("|", name, steady, thrown, limit, next, outcome, expected));
            }

            private static (long Bytes, string Outcome) Of(Func<object?> go, Func<object?>? first)
            {
                var outcome = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 140; round++)
                {
                    if (first is not null) Run(first, ref outcome);
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Run(go, ref outcome);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 100 && bytes < least) least = bytes;
                }

                return (least, outcome);
            }

            private static void Run(Func<object?> go, ref string outcome)
            {
                try { go(); }
                catch (Exception raised) { outcome = raised.GetType().Name; }
            }
        }


        """;

    private static string PartitionProgram()
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        var index = 0;
        var rows = from root in new[] { "Array", "List" }
                   from partition in Partitions
                   from terminal in Measurable
                   from raising in new[]
                   {
                       "static x => throw new InvalidOperationException()",
                       "(Func<int, bool>)null!",
                   }
                   select (root, partition, terminal, raising);
        foreach (var (root, (state, links), terminal, raising) in rows)
        {
            var name = root + " " + state + " " + terminal + (raising.Contains("null!") ? " null" : " throws");
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            sites.Append(Measurement(index++, "Data." + root, links, terminal, raising));
        }

        return Measured.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal) + sites;
    }

    private static string Measurement(int index, string root, string[] links, string terminal, string raising)
    {
        var calls = links.Select(link => link.Split(':')).ToList();
        var chain = root + string.Concat(calls.Select(call => "." + call[0] + "(" + call[1] + ")"));
        var linq = calls.Aggregate(
            root,
            (source, call) => "Enumerable." + call[0] + "(" + source + ", " + call[1] + ")");
        var passing = terminal switch
        {
            "All" => "x => x > 0",
            "SingleOrDefault" => "x => x == 9",
            _ => "x => x > 4",
        };
        return "static class S" + index + "\n{\n    public static void Run(string name) => Cost.Row(name,\n"
            + "        static () => { _ = " + chain + "." + terminal + "(" + passing + "); return null; },\n"
            + "        static () => { _ = " + chain + "." + terminal + "(" + raising + "); return null; },\n"
            + "        static () => { _ = Enumerable." + terminal + "(" + linq + ", " + raising
            + "); return null; });\n}\n";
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

    // The probe looks its slot up without a query, which the generator would take and give a slot of its own.
    private static string CarrierProbe(string root, string terminal, string predicate) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Reflection;\n\n"
        + root + " a = " + TerminalPredicatePrograms.Value(root, 5) + ";\n"
        + "try { Console.WriteLine(" + Site(terminal, predicate) + "); }\n"
        + "catch (Exception) { Console.WriteLine(\"caught\"); }\n"
        + "var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;\n"
        + "var slots = new List<FieldInfo>();\n"
        + "foreach (var type in typeof(Program).Assembly.GetTypes()) foreach (var f in type.GetFields(flags))\n"
        + "    if (f.Name.StartsWith(\"s_free\") && !type.Name.StartsWith(\"Wide\")\n"
        + "        && f.FieldType.Name.EndsWith(\"Carrier\")) slots.Add(f);\n"
        + "if (slots.Count != 1) throw new InvalidOperationException(\"free slots: \" + slots.Count);\n"
        + "var free = slots[0];\n"
        + "var carrier = free.FieldType;\n"
        + "var slot = free.GetValue(null);\n"
        + "Console.WriteLine(\"slot \" + (slot is not null));\n"
        + "if (slot is not null) foreach (var f in carrier.GetFields(BindingFlags.Instance | BindingFlags.Public"
        + " | BindingFlags.NonPublic).OrderBy(f => f.Name))\n"
        + "    Console.WriteLine(f.Name + \" \" + (f.GetValue(slot) is null));\n";
}

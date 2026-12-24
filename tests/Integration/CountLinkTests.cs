using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CountLinkTests
{
    private const string Methods = """

        static class C
        {
            public static int N(int value) { Console.WriteLine("count " + value); return value; }
            public const int Minus = -2;
            public static int Fail()
            {
                Console.WriteLine("count throws");
                throw new InvalidOperationException("count");
            }
            public static Func<int, bool> Where(Func<int, bool> f) { Console.WriteLine("arg where"); return f; }
            public static Func<int, int> Select(Func<int, int> f) { Console.WriteLine("arg select"); return f; }
        }
        """;

    private const string Own = """

        class Own(int[] items)
        {
            public int[] Take(int count) => items;
            public List<int> Skip(int count) => new(items);
        }
        static class Taking
        {
            public static int[] Skip(this int[] items, int count) { Console.WriteLine("own Skip"); return items; }
        }
        """;

    public static TheoryData<bool, string> Counts
    {
        get
        {
            var data = new TheoryData<bool, string>();
            string[] forms =
            [
                "2", "0", "-3", "C.Minus", "int.MaxValue", "int.MinValue", "local", "C.N(1)", "C.N(-1)",
                "a.Where(x => T.P(x)).Count()",
            ];
            foreach (var form in forms)
            {
                data.Add(false, form);
                data.Add(true, form);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Counts))]
    public void ARefusedCountChainPrintsWhatSystemLinqPrintsForEveryFormOfTheCount(bool overList, string count)
    {
        var chain = Root(overList) + ".Where(C.Where(x => T.P(x))).Skip(" + count + ")"
            + ".Select(C.Select(x => T.F(x))).Sum()";
        var taken = Root(overList) + ".Take(" + count + ").ToArray()";

        var source = Program("var local = a.Length - 3;\nConsole.WriteLine(" + chain + ");\n"
            + "Console.WriteLine(string.Join(\",\", " + taken + "));");

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Parity.AssertSame(classic, generated);
    }

    [Theory]
    [InlineData("Skip")]
    [InlineData("Take")]
    public void ANullSourceFailsAfterTheCountIsEvaluatedAsSystemLinqDoes(string name)
    {
        var statement = "int[] none = null!;\ntry { Console.WriteLine(none." + name + "(C.N(1)).Count()); }\n"
            + "catch (ArgumentNullException e) { Console.WriteLine(\"ANE \" + e.ParamName); }";

        var result = Parity.Intercepted(Program(statement));

        Assert.Equal(Lines("count 1", "ANE source"), result.Output);
    }

    [Theory]
    [InlineData("Skip")]
    [InlineData("Take")]
    public void AThrowingCountStopsTheChainAtItsOwnLink(string name)
    {
        var chain = "a.Where(C.Where(x => T.P(x)))." + name + "(C.Fail()).Select(C.Select(x => T.F(x))).Sum()";
        var statement = "try { Console.WriteLine(" + chain + "); }\n"
            + "catch (InvalidOperationException e) { Console.WriteLine(e.Message); }";

        var result = Parity.Untouched(Program(statement));

        Assert.Equal(Lines("arg where", "count throws", "count"), result.Output);
    }

    [Theory]
    [InlineData("new Own(a).Take(C.N(2)).Where(x => T.P(x)).Count()")]
    [InlineData("new Own(a).Skip(1).Select(x => T.F(x)).Sum()")]
    [InlineData("a.Skip(1).Where(x => T.P(x)).Count()")]
    public void AConsumersOwnMethodNamedSkipOrTakeStaysTheRootOfAnInterceptedChain(string chain)
    {
        var source = Program("Console.WriteLine(" + chain + ");") + Own;

        var result = Parity.Intercepted(source);
        var entry = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(2, Parity.InterceptorCount(result));
        Assert.Equal(ReportDescriptors.InterceptedId, entry.Id);
        Assert.Equal(2, entry.Chain.Split('.').Length);
    }

    [Theory]
    [InlineData("SkipWhile(x => T.P(x))", "SkipWhile")]
    [InlineData("TakeWhile(x => T.P(x))", "TakeWhile")]
    [InlineData("SkipLast(1)", "SkipLast")]
    [InlineData("TakeLast(1)", "TakeLast")]
    public void TheOtherPartitionOperatorsAreNoLinkAndSplitTheChain(string call, string name)
    {
        var run = Harness.Report(Program("Console.WriteLine(a." + call + ".Count());"));
        var chains = ReportReader.Chains(run.Report);

        Assert.Equal(2, chains.Length);
        Assert.Equal(name, Assert.Single(chains, chain => chain.Chain == name).Link);
        Assert.Equal("RootTypeNotSupported", Assert.Single(chains, chain => chain.Chain == "Count").Reason);
    }

    [Fact]
    public void AGenericSiteWithACountLinkIsInterceptedAndBehavesAsSystemLinq()
    {
        const string Generic = "\nstatic class G\n{\n"
            + "    public static int Run<T>(T[] items) => items.Skip(1).Count();\n}\n";
        var source = Program("Console.WriteLine(G.Run(a));") + Generic;

        var run = Harness.Report(source);
        var entry = Assert.Single(ReportReader.Chains(run.Report));

        Assert.Equal(ReportDescriptors.InterceptedId, entry.Id);
        Parity.Intercepted(source);
    }

    [Theory]
    [InlineData(OperatorKind.Skip)]
    [InlineData(OperatorKind.Take)]
    public void TheCheckHoldsACountAfterTheWhereClassesAndRefusesASelectDirectlyAboveIt(OperatorKind operation)
    {
        foreach (var chain in EmitterPlans.Chains)
        {
            var plan = EmitterPlans.Build(chain, TerminalKind.ToList);
            for (var at = 0; at <= chain.Length; at++)
            {
                var element = at == 0 ? plan.ElementType : plan.Stages[at - 1].ResultElementType;
                var count = new Stage(operation, ArgumentKind.Count, "int", element, EmitterPlans.At(9));
                var held = plan with { Stages = [.. plan.Stages.Take(at), count, .. plan.Stages.Skip(at)] };

                var result = Emitter.Check(held);

                // After a Where the count is held over one run of Where with its Selects, and no Select lies on it.
                var before = chain[..at];
                var failing = !before.Contains('W') ? -1
                    : !before.TrimEnd('S').All(letter => letter == 'W') ? at
                    : at < chain.Length && chain[at] == 'S' ? at + 1
                    : -1;
                var refusal = failing < 0 ? (RefusalReason?)null : RefusalReason.LinkOutsideUnitTable;
                Assert.Equal((refusal, failing), (result.Refusal, result.FailingLink));
            }
        }
    }

    private static string Root(bool overList) => overList ? "new List<int>(a)" : "a";

    private static string Program(string statement) => ChainPrograms.Wrap(ChainPrograms.Array(5), statement) + Methods;

    private static string Lines(params string[] lines) =>
        string.Concat(lines.Select(line => line + Environment.NewLine));
}

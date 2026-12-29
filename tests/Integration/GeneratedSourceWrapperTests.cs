using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratedSourceWrapperTests
{
    // Every chain runs twice, so the second run reads the carriers the first one put back.
    private const string Wrappers = """
        var l = new List<int> { 7, 8 };
        for (var round = 0; round < 2; round++)
        {
            Console.WriteLine(string.Join(",", Enumerable.Range(1, 3).Append(5).Prepend(T.F(0)).ToList()));
            Console.WriteLine(string.Join(",", Enumerable.Repeat(4, 3).Concat(a).Concat(l).ToArray()));
            Console.WriteLine(Enumerable.Range(1, 3).Append(5).Contains(5));
            Console.WriteLine(Enumerable.Repeat("x", 2).Append("y").Last());
            Console.WriteLine(Enumerable.Range(1, 3).Select(x => T.F(x)).Append(2).Count());
            Console.WriteLine(Enumerable.Range(1, 3).Select(x => T.F(x)).Concat(a).Count());
            Console.WriteLine(Enumerable.Range(1, 4).Where(x => T.P(x)).Prepend(2).ElementAt(1));
            Console.WriteLine(Enumerable.Range(1, 3).Skip(3).Append(2).Sum());
            Console.WriteLine(Enumerable.Range(1, 3).Take(0).Concat(a).Sum());
            Console.WriteLine(Enumerable.Range(5, 0).Append(2).Count());
        }
        """;

    private const string Operands = """
        var l = new List<int> { 7, 8 };
        int[]? none = null;
        for (var round = 0; round < 2; round++)
        {
            Console.WriteLine(string.Join(",", a.Concat(Enumerable.Range(T.F(1), 3)).ToList()));
            Console.WriteLine(string.Join(",", l.Concat(Enumerable.Repeat(T.F(2), 2)).ToArray()));
            Console.WriteLine(a.Concat(Enumerable.Range(3, 0)).Count());
            Console.WriteLine(new int[0].Concat(Enumerable.Range(3, 2)).Sum());
            Console.WriteLine(Enumerable.Range(1, 3).Concat(Enumerable.Repeat(9, 2)).Sum());
            Console.WriteLine(Enumerable.Range(0, 0).Concat(Enumerable.Repeat(4, 2)).Sum());
            Console.WriteLine(Enumerable.Repeat(1, 2).Concat(Enumerable.Range(3, 2)).Concat(l).Last());
            Console.WriteLine(a.Where(x => T.P(x)).Concat(Enumerable.Range(3, 2)).Contains(4));
            Console.WriteLine(a.Where(x => T.P(x)).Concat(Enumerable.Range(3, 0)).ElementAt(0));
            Console.WriteLine(string.Join(",", a.Select(x => T.F(x)).Concat(Enumerable.Repeat(0, 2)).ToArray()));
            try { a.Concat(Enumerable.Range(T.F(1), -1)).Count(); }
            catch (ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
            try { none!.Concat(Enumerable.Range(T.F(1), 1)).Count(); }
            catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
        }
        """;

    [Theory]
    [InlineData(Wrappers)]
    [InlineData(Operands)]
    public void AWrapperOverOrOfAGeneratedSourceAnswersAsSystemLinq(string statements)
    {
        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(3), statements));

        Assert.NotEmpty(result.Output);
    }

    [Theory]
    [InlineData("Range(3, 2)")]
    [InlineData("Repeat(3, 2)")]
    public void TheCallOfAGeneratedOperandIsInterceptedWithItsChain(string operand)
    {
        var statement = "Console.WriteLine(a.Concat(Enumerable." + operand + ").Count());";

        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(3), statement));

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    private static readonly string[] Generated = ["Enumerable.Range(1, 3)", "Enumerable.Repeat(4, 3)"];

    private static readonly string[] States = ["", ".Select(x => T.F(x))", ".Where(x => T.P(x))"];

    public static TheoryData<TerminalKind> Terminals => [.. TerminalForms.Tabled];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void EveryTerminalOverAWrappedGeneratedSourceAnswersAsSystemLinq(TerminalKind terminal)
    {
        var call = "." + TerminalForms.Method(terminal) + "(" + Argument(terminal) + ")";
        string[] wrappers = [".Append(5)", ".Prepend(5)", ".Concat(a)"];

        Taken(
        [
            .. from root in Generated
               from state in States
               from wrapper in wrappers
               select "V.Show(" + root + state + wrapper + call + ")",
        ]);
    }

    [Fact]
    public void AnyOverAWrapperOfASelectedSourceRunsNoSelector()
    {
        string[] wrappers = [".Append(2)", ".Prepend(2)", ".Concat(a)", ".Concat(l)", ".Append(2).Prepend(3)"];

        var output = Taken(
        [
            .. from root in Generated
               from wrapper in wrappers
               select root + ".Select(x => T.F(x))" + wrapper + ".Any()",
        ]);

        Assert.DoesNotContain(
            output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries),
            line => line.StartsWith('f'));
    }

    [Fact]
    public void AStageAfterAWrapperRunsOverTheSegmentsInSystemLinqsOrder()
    {
        string[] wrappers =
        [
            ".Append(T.F(9))", ".Prepend(T.F(8))", ".Concat(a)", ".Append(1).Prepend(2)", ".Concat(a).Concat(l)",
        ];
        string[] later =
        [
            ".Select(x => T.F(x)).ToList()", ".Where(x => T.P(x)).Sum()",
            ".Where(x => T.P(x)).Select(x => T.F(x)).ToArray()", ".Select(x => T.F(x)).Where(x => T.P(x)).First()",
        ];

        Taken(
        [
            .. from root in Generated
               from state in States
               from wrapper in wrappers
               from after in later
               select "V.Show(" + root + state + wrapper + after + ")",
        ]);
    }

    [Fact]
    public void ANullSecondOperandBehindAGeneratedFirstOperandFailsAsSystemLinq()
    {
        string[] roots = [.. Generated, "Enumerable.Range(1, 0)", "Enumerable.Repeat(4, 0)"];
        string[] nulls = [".Concat((int[])null!)", ".Concat((List<int>)null!)"];
        string[] ends = [".Count()", ".Sum()", ".ToList()"];
        string[] chains =
        [
            .. from root in roots
               from state in States.Append(".Append(1)")
               from second in nulls
               from end in ends
               select "V.Show(" + root + state + second + end + ")",
        ];

        var output = Taken(chains);

        Assert.Equal(chains.Length, output.Split("System.ArgumentNullException second").Length - 1);
    }

    [Fact]
    public void TheCountOfAGeneratedOperandIsAddedWithSystemLinqsCheckedAddition()
    {
        string[] over =
        [
            "Enumerable.Range(0, int.MaxValue).Concat(Enumerable.Range(0, 1)).Count()",
            "Enumerable.Repeat(1, int.MaxValue).Concat(Enumerable.Repeat(2, int.MaxValue)).Count()",
            "a.Concat(Enumerable.Range(0, int.MaxValue)).Count()",
            "l.Concat(Enumerable.Repeat(0, int.MaxValue - 1)).Count()",
        ];
        string[] within =
        [
            "a.Concat(Enumerable.Repeat(0, int.MaxValue - 2)).Count()",
            "l.Concat(Enumerable.Range(0, int.MaxValue - 2)).Count()",
            "Enumerable.Range(0, int.MaxValue - 1).Concat(Enumerable.Repeat(7, 1)).Count()",
        ];

        var output = Taken([.. over, .. within]);

        Assert.Equal(over.Length, output.Split("System.OverflowException").Length - 1);
        Assert.Equal(within.Length, output.Split("= " + int.MaxValue).Length - 1);
    }

    [Fact]
    public void TheCountOfAGeneratedRootWithAnAppendedItemIsSystemLinqsNearTheIntLimit() => Taken(
    [
        "Enumerable.Range(0, int.MaxValue).Append(5).Count()",
        "Enumerable.Range(0, int.MaxValue).Prepend(5).Count()",
        "Enumerable.Repeat(1, int.MaxValue).Append(5).Count()",
        "Enumerable.Range(0, int.MaxValue - 1).Append(5).Count()",
    ]);

    private static string Argument(TerminalKind terminal) => TerminalForms.Argument(terminal) switch
    {
        TerminalArgumentForm.None => "",
        TerminalArgumentForm.Index => "1",
        TerminalArgumentForm.Value => "4",
        TerminalArgumentForm.Second => "new[] { 2, 3 }",
        TerminalArgumentForm.Fold => "(x, y) => x - y",
        TerminalArgumentForm.SeededFold => "7, (x, y) => x - y",
        TerminalArgumentForm.SelectedFold => "7, (x, y) => x - y, x => x * 2",
        TerminalArgumentForm.KeySelector => "x => x",
        TerminalArgumentForm.ElementSelectors => "x => x, x => x * 2",
        _ => "x => T.P(x)",
    };

    // Every expression is one chain that the report has as intercepted, and prints what System.Linq prints.
    private static string Taken(string[] expressions)
    {
        var source = RootPrograms.Of(
            "int[] a = { 10, 11 };\nvar l = new List<int> { 20, 21 };\n"
            + string.Join('\n', expressions.Select((text, at) => "T.Run(\"" + at + "\", () => " + text + ");"))) + """


            static class V
            {
                public static object? Show<R>(R value) => value is System.Collections.IEnumerable all
                    ? string.Join(",", all.Cast<object>()) : value;
            }
            """;
        var run = Harness.Report(source);

        var result = Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        var chains = ReportReader.Chains(run.Report)
            .Where(chain => !chain.Chain.StartsWith("Cast", StringComparison.Ordinal))
            .ToArray();
        var left = chains.Where(chain => chain.Outcome != "Intercepted")
            .Select(chain => chain.Chain + " " + chain.Reason + " " + chain.Link);
        Assert.True(!left.Any(), string.Join('\n', left.Distinct()));
        Assert.Equal(expressions.Length, chains.Length);
        return result.Output;
    }
}

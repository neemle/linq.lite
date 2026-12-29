using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ProvenSourceRootTests
{
    private const string Chain = ".Where(x => T.P(x)).Select(x => T.F(x))";

    private const string Data =
        "var a = new[] { 1, 2, 3 }; var l = new List<int> { 1, 2, 3 }; IEnumerable<int> e = a; IList<int> i = a;\n"
        + "int[] noArray = a.Length < 0 ? a : null!; List<int> noList = a.Length < 0 ? l : null!;\n"
        + "string[] texts = { \"a\" };\n";

    public static TheoryData<string> Proven =>
    [
        "((IEnumerable<int>)a)", "((IEnumerable<int>)l)", "(a as IEnumerable<int>)", "(l as IEnumerable<int>)",
        "a.AsEnumerable()", "l.AsEnumerable()", "Enumerable.AsEnumerable(a)", "Enumerable.AsEnumerable(l)",
        "((IEnumerable<int>)(a))", "((IEnumerable<int>)a.AsEnumerable())", "((IEnumerable<int>)l).AsEnumerable()",
        "(l as IEnumerable<int>)!", "((IEnumerable<int>)new[] { 3, 1 })", "((IEnumerable<int>)a.ToList())",
        "((IEnumerable<int>)Array.Empty<int>())", "((IEnumerable<int>)new List<int>())",
    ];

    public static TheoryData<string, string> Unproven => new()
    {
        { "e", ".Where(x => T.P(x)).Count()" },
        { "((IEnumerable<int>)e)", ".Where(x => T.P(x)).Count()" },
        { "e.AsEnumerable()", ".Where(x => T.P(x)).Count()" },
        { "i", ".Where(x => T.P(x)).Count()" },
        { "((IList<int>)a)", ".Where(x => T.P(x)).Count()" },
        { "((ICollection<int>)l)", ".Where(x => T.P(x)).Count()" },
        { "((IReadOnlyList<int>)l)", ".Where(x => T.P(x)).Count()" },
        { "((IEnumerable<int>)(object)a)", ".Where(x => T.P(x)).Count()" },
        { "((IEnumerable<object>)texts)", ".Where(x => x is string).Count()" },
        { "texts.AsEnumerable<object>()", ".Where(x => x is string).Count()" },
        { "((IEnumerable<int>)new Mapped())", ".Where(x => T.P(x)).Count()" },
    };

    public static TheoryData<TerminalKind> Terminals => [.. TerminalForms.Tabled];

    [Theory]
    [MemberData(nameof(Proven))]
    public void AProvenSourceIsTheRootOfItsChain(string root)
    {
        var source = Program("T.Run(\"chain\", () => " + root + Chain + ".Sum());");
        var run = Harness.Report(source);

        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
        Assert.Contains(ReportReader.Chains(run.Report), chain =>
            chain is { Outcome: "Intercepted", Chain: "Where.Select.Sum" });
        Assert.Equal(3, Parity.InterceptorCount(run.Result));
    }

    [Theory]
    [MemberData(nameof(Unproven))]
    public void AnyOtherSourceKeepsItsRefusal(string root, string chain)
    {
        var source = Program("T.Run(\"chain\", () => " + root + chain + ");");
        var entries = ReportReader.Chains(Harness.Report(source).Report);

        Parity.Untouched(source);
        Assert.Contains(entries, entry => entry is { Reason: "RootTypeNotSupported", Link: "", Chain: "Where.Count" });
    }

    // What holds the value is typed IEnumerable<int>, whatever was assigned to it: a parameter, a field, a property
    // or what a method returns.
    [Theory]
    [InlineData("Of(a)", "static int Of(IEnumerable<int> p) => p.Where(x => T.P(x)).Count();")]
    [InlineData("Of(l)", "static int Of(IEnumerable<int> p) => p.Where(x => T.P(x)).Count();")]
    [InlineData("Holder.Field.Where(x => T.P(x)).Count()", "")]
    [InlineData("Holder.Kept.Where(x => T.P(x)).Count()", "")]
    [InlineData("new Holder().Own.Where(x => T.P(x)).Count()", "")]
    [InlineData("Holder.Property.Where(x => T.P(x)).Count()", "")]
    [InlineData("Holder.Initialised.Where(x => T.P(x)).Count()", "")]
    [InlineData("Holder.Get().Where(x => T.P(x)).Count()", "")]
    [InlineData("Local().Where(x => T.P(x)).Count()", "IEnumerable<int> Local() => new[] { 1, 2, 3 };")]
    public void AParameterFieldPropertyOrResultTypedAsASequenceKeepsItsRefusal(string expression, string function)
    {
        var source = Program("T.Run(\"chain\", () => " + expression + ");\n" + function) + """


            class Holder
            {
                public static IEnumerable<int> Field = new[] { 1, 2, 3 };
                public static readonly IEnumerable<int> Kept = new List<int> { 1, 2, 3 };
                public readonly IEnumerable<int> Own = new[] { 1, 2, 3 };
                public static IEnumerable<int> Property => new[] { 1, 2, 3 };
                public static IEnumerable<int> Initialised { get; } = new[] { 1, 2, 3 };
                public static IEnumerable<int> Get() => new List<int> { 1, 2, 3 };
            }
            """;
        var entries = ReportReader.Chains(Harness.Report(source).Report);

        var result = Parity.Untouched(source);

        Assert.Contains("chain = 2", result.Output, StringComparison.Ordinal);
        var entry = Assert.Single(entries, entry => entry.Chain == "Where.Count");
        Assert.Equal(("RootTypeNotSupported", ""), (entry.Reason, entry.Link));
    }

    [Fact]
    public void AProvenRootGivesTheCodeOfTheChainOverItsSource()
    {
        foreach (var (written, plain) in new[] { ("((IEnumerable<int>)a)", "a"), ("l.AsEnumerable()", "l") })
        {
            var proven = Shared(written);

            Assert.Equal(Shared(plain), proven);
            Assert.NotEmpty(proven);
        }
    }

    [Theory]
    [MemberData(nameof(Terminals))]
    public void EveryTerminalOverAProvenSourceAnswersAsSystemLinq(TerminalKind terminal)
    {
        var call = TerminalForms.Argument(terminal) switch
        {
            TerminalArgumentForm.None => "",
            TerminalArgumentForm.Index => "1",
            TerminalArgumentForm.Value => "2",
            TerminalArgumentForm.Second => "new[] { 2, 3 }",
            TerminalArgumentForm.Fold => "(x, y) => x - y",
            TerminalArgumentForm.SeededFold => "7, (x, y) => x - y",
            TerminalArgumentForm.SelectedFold => "7, (x, y) => x - y, x => x * 2",
            _ => "x => T.P(x)",
        };
        var asked = ".Where(x => x > 1)." + TerminalForms.Method(terminal) + "(" + call + ")";

        Parity.Intercepted(Program(
            "T.Run(\"array\", () => Show(((IEnumerable<int>)a)" + asked + "));\n"
            + "T.Run(\"list\", () => Show(l.AsEnumerable()" + asked + "));\n"
            + "static string Show(object? value) => "
            + "value is IEnumerable<int> all ? string.Join(\",\", all) : \"\" + value;"));
    }

    [Theory]
    [InlineData("((IEnumerable<int>)noArray)")]
    [InlineData("((IEnumerable<int>)noList)")]
    [InlineData("noArray.AsEnumerable()")]
    [InlineData("noList.AsEnumerable()")]
    public void ANullSourceFailsAtTheFirstLink(string root)
    {
        var run = Parity.Intercepted(Program("T.Run(\"null\", () => " + root + Chain + ".Sum());"));

        Assert.Contains("System.ArgumentNullException source", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ASubclassOfListBehindACastAnswersAsSystemLinq() => Parity.Intercepted(Program("""
        List<int> own = new Own { 1, 2, 3 };
        T.Run("own", () => ((IEnumerable<int>)own).Where(x => T.P(x)).Select(x => T.F(x)).Sum());
        T.Run("window", () => own.AsEnumerable().Skip(1).Take(1).First());
        """));

    [Fact]
    public void AProvenSourceInAnExpressionTreeIsRefusedForTheTree()
    {
        var run = Harness.Report(ExpressionTreePrograms.Source(
            "Expression<Func<int[], object>> e = v => ((IEnumerable<int>)v).Where(x => x > 1).Count();"));

        Assert.Equal("ChainShapeNotSupported", Assert.Single(ReportReader.Chains(run.Report)).Reason);
        Assert.Empty(run.Result.GeneratedSources);
    }

    private static string[] Shared(string root) =>
        [.. Harness.Generate([Program("T.Run(\"chain\", () => " + root + Chain + ".Sum());")]).Sources
            .Select(text => string.Join('\n', text.Split('\n')
                .Where(line => !line.Contains("InterceptsLocation", StringComparison.Ordinal))))];

    private static string Program(string statements) => RootPrograms.Of(Data + statements) + """


        class Own : List<int>;

        class Mapped
        {
            public static explicit operator int[](Mapped mapped) => new[] { 1 };
        }
        """;
}

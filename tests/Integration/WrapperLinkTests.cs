using System.Collections.Immutable;
using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;
using EmitLocation = LinqLite.Emit.Location;

namespace LinqLite.Integration.Tests;

public sealed class WrapperLinkTests
{
    private const string Ints = "global::System.Collections.Generic.List<int>";

    private const string Locals = """
        int[] b = { 6 };
        List<int> l = new() { 6 };
        IEnumerable<int> e = b;
        int[]? maybe = b.Length > 0 ? null : b;
        long[] longs = { 7L };
        string[] words = { "w" };
        string?[] holes = { null };
        object[] objects = { "o" };
        int local = b.Length + 4;
        """;

    private const string Members = """

        static class S
        {
            public static int[] Field = { 8 };
            public static List<int> Property => new() { 8 };
            public static int[] Call() { Console.WriteLine("operand"); return new[] { 8 }; }
            public static int Item() { Console.WriteLine("item"); return 9; }
        }
        class Listed : List<int> { }
        class Generic<T> : List<T> { }
        """;

    private static readonly EmitLocation Nowhere = new(1, "nowhere", "nowhere");

    public static TheoryData<string, OperatorKind, string> Items => new()
    {
        { "a.Append(9)", OperatorKind.Append, "int" },
        { "a.Prepend(local)", OperatorKind.Prepend, "int" },
        { "a.Append(S.Item())", OperatorKind.Append, "int" },
        { "new List<int>(a).Prepend(9)", OperatorKind.Prepend, "int" },
        { "longs.Append(1)", OperatorKind.Append, "long" },
        { "longs.Prepend(local)", OperatorKind.Prepend, "long" },
        { "words.Append(null!)", OperatorKind.Append, "string" },
        { "holes.Prepend(null)", OperatorKind.Prepend, "string?" },
    };

    public static TheoryData<string, string, RootKind> Operands => new()
    {
        { "b", "int[]", RootKind.Array },
        { "l", Ints, RootKind.List },
        { "S.Field", "int[]", RootKind.Array },
        { "S.Property", Ints, RootKind.List },
        { "S.Call()", "int[]", RootKind.Array },
        { "(int[])e", "int[]", RootKind.Array },
        { "default(int[])!", "int[]", RootKind.Array },
        { "(List<int>)null!", Ints, RootKind.List },
        { "maybe!", "int[]", RootKind.Array },
        { "new[] { 1 }", "int[]", RootKind.Array },
        { "b.Distinct().ToArray()", "int[]", RootKind.Array },
        { "b.ToList()", Ints, RootKind.List },
        { "second: b", "int[]", RootKind.Array },
        { "b.Length > 0 ? b : null!", "int[]", RootKind.Array },
    };

    public static TheoryData<string> RefusedOperands => new(
    [
        "new List<string>(words).Concat((IEnumerable<object>)objects)",
        "new List<string>(words).Concat(new HashSet<object>(objects))",
    ]);

    public static TheoryData<string> OtherOperands => new(
    [
        "a.Concat(e)",
        "a.Concat((ICollection<int>)b)",
        "a.Concat((IList<int>)b)",
        "a.Concat(new Listed())",
        "a.Concat(new Generic<int>())",
        "a.Concat(b.Where(x => x > 0))",
        "a.Concat(null!)",
        "a.Concat((null)!)",
        "a.Concat(default!)",
        "a.Concat([1])",
    ]);

    [Theory]
    [MemberData(nameof(Items))]
    public void AnItemLinkCarriesTheElementOfTheLinkAndNothingOfTheValue(
        string chain, OperatorKind operation, string element)
    {
        var (stages, stopped) = Read(chain + ".Count()");

        Assert.Null(stopped);
        var expected = new Stage(operation, ArgumentKind.Item, element, element, Nowhere);
        Assert.Equal(expected, Assert.Single(stages));
    }

    [Theory]
    [MemberData(nameof(Operands))]
    public void ASequenceLinkCarriesTheStaticTypeAndTheRootKindOfItsOperand(string operand, string type, RootKind kind)
    {
        var (stages, stopped) = Read("a.Concat(" + operand + ").Count()");

        Assert.Null(stopped);
        var expected = new Stage(OperatorKind.Concat, ArgumentKind.Sequence, type, "int", Nowhere, kind);
        Assert.Equal(expected, Assert.Single(stages));
    }

    [Theory]
    [MemberData(nameof(Operands))]
    public void AChainWithAnAcceptedOperandIsIntercepted(string operand, string type, RootKind kind)
    {
        Assert.NotEmpty(type + kind);
        AssertRunsAsSystemLinq("a.Concat(" + operand + ")", string.Empty);
    }

    // The chain runs with the generator and without it, and either prints what the chain gives or what it raises.
    private static void AssertRunsAsSystemLinq(string chain, string reason)
    {
        var source = Program(
            "try { Console.WriteLine(" + chain + ".Count()); }\n"
            + "catch (ArgumentNullException x) { Console.WriteLine(\"ANE \" + x.ParamName); }\n"
            + "try { foreach (var x in " + chain + ".ToList()) Console.WriteLine(x); }\n"
            + "catch (ArgumentNullException x) { Console.WriteLine(\"ANE \" + x.ParamName); }");

        var classic = Harness.Classic(source);
        var run = Harness.Report(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Parity.AssertSame(classic, run.Result);
        var chains = ReportReader.Chains(run.Report);
        foreach (var text in new[] { "Concat.Count", "Concat.ToList" })
        {
            Assert.Equal(reason, Assert.Single(chains, one => one.Chain == text).Reason);
        }
    }

    [Fact]
    public void AChainInsideAnOperandIsStillInterceptedOnItsOwn()
    {
        var source = Program("Console.WriteLine(a.Append(1).Concat(b.Where(x => x > 0).ToArray()).Count());");

        var result = Parity.Intercepted(source);
        var chains = ReportReader.Chains(Harness.Report(source).Report);

        Assert.Equal(5, Parity.InterceptorCount(result));
        Assert.Equal(
            ["Append.Concat.Count:", "Where.ToArray:"],
            chains.Select(chain => chain.Chain + ":" + chain.Reason).Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(RefusedOperands))]
    public void AnOperandThatChangesTheElementIsNoStage(string chain)
    {
        var (stages, stopped) = Read(chain + ".Count()");

        Assert.Empty(stages);
        Assert.Equal((RefusalReason.LinkOutsideUnitTable, "Concat"), (stopped!.Reason, stopped.Link));
        AssertRefused(chain + ".Count()", "Concat.Count", "Concat");
    }

    [Theory]
    [MemberData(nameof(OtherOperands))]
    public void AnOperandOfAnyOtherTypeIsTakenAsASequence(string chain)
    {
        var (stages, stopped) = Read(chain + ".Count()");

        Assert.Null(stopped);
        var expected = new Stage(
            OperatorKind.Concat,
            ArgumentKind.Sequence,
            "global::System.Collections.Generic.IEnumerable<int>",
            "int",
            Nowhere,
            RootKind.Collection,
            OperandShape: chain.Contains("(new ", StringComparison.Ordinal) ? OperandShape.Closed : OperandShape.Open);
        Assert.Equal(expected, Assert.Single(stages));
        AssertRunsAsSystemLinq(chain, string.Empty);
    }

    [Theory]
    [InlineData("objects.Concat(words)")]
    [InlineData("words.Concat(objects)")]
    public void AnOperandOrARootReadAsAnArrayOfAWiderElementRunsAsSystemLinq(string chain) =>
        AssertRunsAsSystemLinq(chain, string.Empty);

    [Theory]
    [InlineData("objects.Concat(new List<string>(words))", "object")]
    public void AnOperandOfAnotherElementSpellingIsASequenceOfTheChainsElement(string chain, string element)
    {
        var (stages, stopped) = Read(chain + ".Count()");

        Assert.Null(stopped);
        Assert.Equal(
            ("global::System.Collections.Generic.IEnumerable<" + element + ">", element),
            (Assert.Single(stages).ArgumentType, stages[0].ResultElementType));
        AssertRunsAsSystemLinq(chain, string.Empty);
    }

    [Theory]
    [InlineData("words.Concat(words)", "string")]
    [InlineData("words.Concat(new[] { \"v\" })", "string")]
    public void WithoutANullableContextAnOperandOfTheSameElementIsAccepted(string chain, string element)
    {
        var (stages, stopped) = Read(chain + ".Count()", "#nullable disable\n");

        Assert.Null(stopped);
        var expected = new Stage(
            OperatorKind.Concat, ArgumentKind.Sequence, element + "[]", element, Nowhere, RootKind.Array);
        Assert.Equal(expected, Assert.Single(stages));
    }

    // A first link that reads the root wider widens the plan's element, so its stage has no other text to carry.
    [Theory]
    [InlineData("words.Concat(holes)", "string?[]", "string?")]
    [InlineData("holes.Concat(words)", "string[]", "string?")]
    [InlineData("words.Concat<string?>(words)", "string[]", "string?")]
    public void AnOperandOrARootThatDiffersInAnnotationsIsAStageThatReadsTheElementOfTheLink(
        string chain, string operand, string element)
    {
        var (stages, stopped) = Read(chain + ".Count()");

        Assert.Null(stopped);
        var expected = new Stage(
            OperatorKind.Concat, ArgumentKind.Sequence, operand, element, Nowhere, RootKind.Array);
        Assert.Equal(expected, Assert.Single(stages));
        Assert.Equal(element, Planned(chain + ".Count()").ElementType);
        AssertInterceptedWithItsElements(chain);
    }

    [Theory]
    [InlineData("words.Where(x => x.Length > 0).Concat(holes)", "string?[]")]
    [InlineData("words.Where(x => x.Length > 0).Concat<string?>(words)", "string[]")]
    public void ALinkBehindAnotherThatReadsAWiderAnnotationCarriesTheElementItReads(string chain, string operand)
    {
        var (stages, stopped) = Read(chain + ".Count()");

        Assert.Null(stopped);
        Assert.Equal(2, stages.Length);
        Assert.Equal(
            (operand, "string?", "string?"),
            (stages[1].ArgumentType, stages[1].ResultElementType, stages[1].Consumed));
        AssertInterceptedWithItsElements(chain);
    }

    private static void AssertInterceptedWithItsElements(string chain) => Parity.Intercepted(Program(
        "foreach (var x in " + chain + ".ToList()) Console.WriteLine(x ?? \"null\");\n"
        + "Console.WriteLine(" + chain + ".Count());"));

    [Theory]
    [InlineData("a.Concat(null!)")]
    [InlineData("a.Concat((int[])null!)")]
    [InlineData("a.Concat(maybe!)")]
    public void ANullOperandRaisesAsSystemLinqDoesAndNamesSecond(string chain)
    {
        var statement = "try { Console.WriteLine(" + chain + ".Count()); }\n"
            + "catch (ArgumentNullException x) { Console.WriteLine(\"ANE \" + x.ParamName); }";

        var result = Parity.Intercepted(Program(statement));

        Assert.Equal("ANE second" + Environment.NewLine, result.Output);
    }

    [Theory]
    [InlineData("a.Concat(b).Where(x => T.P(x)).Skip(1).Append(1).Count()", "Concat.Where.Skip.Append.Count", "Append")]
    [InlineData("a.Append(1).Take(1..3).Count()", "Append.Take.Count", "Take")]
    [InlineData("a.Append(1).Concat(e).Count()", "Append.Concat.Count", "Concat")]
    [InlineData("a.Concat(b).Concat(e).Count()", "Concat.Concat.Count", "Concat")]
    [InlineData("a.Concat(e).Append(1).Count()", "Concat.Append.Count", "Concat")]
    [InlineData("a.Select(x => new { x }).Append(null!).Skip(1).Count()", "Select.Append.Skip.Count", "Skip")]
    [InlineData("a.Append(1).ToLookup(x => x)", "Append.ToLookup", "ToLookup")]
    public void AReportNamesEveryLinkOfTheChainAndTheFailingOne(string chain, string text, string link) =>
        AssertRefused(chain, text, link);

    [Fact]
    public void AGenericSiteIsRefusedAtTheLinkBehindTheNewOne()
    {
        const string Generic = "\nstatic class G\n{\n"
            + "    public static int Run<T>(T[] items, T item) => items.Append(item).Concat(items).Count();\n}\n";
        var source = Program("Console.WriteLine(G.Run(a, 1));") + Generic;

        var entry = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(("LinkOutsideUnitTable", "Concat"), (entry.Reason, entry.Link));
        Parity.Untouched(source);
    }

    [Theory]
    [InlineData("foreach (var v in a.Append(1)) Console.WriteLine(v);", "Append:NoTerminal:")]
    [InlineData("Console.WriteLine(e.Append(1).Count());", "Append.Count:RootTypeNotSupported:")]
    [InlineData("Console.WriteLine(Enumerable.Concat(a, b).Count());", "Concat.Count::")]
    [InlineData(
        "Console.WriteLine(a.Concat(b).Cast<int>().Count());",
        "Concat.Cast:LinkOutsideUnitTable:Cast|Count:RootTypeNotSupported:")]
    [InlineData(
        "Console.WriteLine(a.Append(1).ToArray().Where(x => x > 1).Count());",
        "Append.ToArray::|Where.Count::")]
    public void EntriesThatChangeWithTheNewLinksAreTheseAndNothingElse(string statement, string entries)
    {
        var chains = ReportReader.Chains(Harness.Report(Program(statement)).Report);

        var written = chains.OrderBy(chain => chain.Start).ThenBy(chain => chain.Chain.Length)
            .Select(chain => chain.Chain + ":" + chain.Reason + ":" + chain.Link);
        Assert.Equal(entries.Split('|').Order(StringComparer.Ordinal), written.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("new Own(a).Append(1).Where(x => T.P(x)).Count()")]
    [InlineData("new Own(a).Prepend(S.Item()).Where(x => T.P(x)).Count()")]
    [InlineData("new Own(a).Concat(b).Where(x => T.P(x)).Count()")]
    [InlineData("a.Append(\"own\").Where(x => T.P(x)).Count()")]
    public void AConsumersOwnMethodOfTheSameNameIsNoLink(string chain)
    {
        const string Own = """

            class Own(int[] items)
            {
                public int[] Append(int item) => items;
                public int[] Prepend(int item) => items;
                public int[] Concat(int[] second) => second;
            }
            static class Appending
            {
                public static int[] Append(this int[] items, string tag) { Console.WriteLine(tag); return items; }
            }
            """;
        var source = Program("Console.WriteLine(" + chain + ");") + Own;

        var result = Parity.Intercepted(source);
        var entry = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(2, Parity.InterceptorCount(result));
        Assert.Equal("Where.Count", entry.Chain);
    }

    [Theory]
    [InlineData("string.Concat(\"a\", \"b\").Count()", "Count")]
    [InlineData("new System.Text.StringBuilder(\"a\").Append(1).ToString().Count()", "Count")]
    public void TheMethodsOfStringsAreNoLinks(string chain, string text)
    {
        var chains = ReportReader.Chains(Harness.Report(Program("Console.WriteLine(" + chain + ");")).Report);

        Assert.Equal(text, Assert.Single(chains).Chain);
    }

    [Theory]
    [InlineData("a.Append(1)", "a.Append(2)")]
    [InlineData("a.Prepend(local)", "a.Prepend(b.Length)")]
    [InlineData("a.Concat(b)", "a.Concat(maybe!)")]
    [InlineData("a.Concat(b)", "a.Concat(S.Call())")]
    [InlineData("a.Concat(l)", "a.Concat(b.ToList())")]
    public void AnotherValueOrOperandExpressionOfTheSameTypeGivesTheSameStages(string before, string after)
    {
        var first = Read(before + ".Count()").Stages;
        var second = Read(after + ".Count()").Stages;

        Assert.Equal(first, second);
    }

    [Theory]
    [InlineData("a.Concat(b)", "a.Concat(l)")]
    [InlineData("a.Append(1)", "a.Prepend(1)")]
    [InlineData("a.Append(1)", "longs.Append(1)")]
    public void AnotherStaticTypeOrOperatorGivesOtherStages(string before, string after)
    {
        var first = Read(before + ".Count()").Stages;
        var second = Read(after + ".Count()").Stages;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void AnEditOfAnItemOrAnOperandLeavesTheOutputOfThePipelineAsItWas()
    {
        var before = Program("Console.WriteLine(a.Append(1).Concat(b).Cast<int>().Count());");
        var after = before.Replace("Append(1).Concat(b)", "Append(2).Concat(maybe!)", StringComparison.Ordinal);

        // A run with no document to render tracks no step, so a chain of another file is intercepted.
        var run = Harness.Rerun([before, Intercepted], [after, Intercepted]);

        Assert.All(
            run.Reasons(TrackingNames.Collected),
            reason => Assert.True(reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));
    }

    private const string Intercepted = "using System.Linq;\n\n"
        + "static class Kept { public static int Run(int[] a) => a.Where(x => x > 1).Count(); }\n";

    private static void AssertRefused(string chain, string text, string link)
    {
        var source = Program("Console.WriteLine(" + chain + ");");

        var entry = Assert.Single(ReportReader.Chains(Harness.Report(source).Report), one => one.Chain == text);

        Assert.Equal(("LinkOutsideUnitTable", link), (entry.Reason, entry.Link));
        Parity.Untouched(source);
    }

    private static string Program(string statement) =>
        ChainPrograms.Wrap(ChainPrograms.Array(3), Locals + "\n" + statement) + Members;

    private static (Compilation Compilation, SemanticModel Model, ChainWalk Walk) Walked(string chain, string header)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var compilation = Harness.Compiled([header + Program("Console.WriteLine(" + chain + ");")]).Output;
        var tree = compilation.SyntaxTrees.Single();
        var model = compilation.GetSemanticModel(tree);
        var end = tree.GetRoot(cancellation).DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(call => call.ToString().StartsWith(chain, StringComparison.Ordinal));
        return (compilation, model, ChainWalk.Of(model, end, cancellation));
    }

    private static ChainPlan Planned(string chain)
    {
        var (_, model, walk) = Walked(chain, string.Empty);
        return PlanBuilder.Build(model, walk, TestContext.Current.CancellationToken)!;
    }

    private static (ImmutableArray<Stage> Stages, PlanAttempt? Stopped) Read(string chain, string header = "")
    {
        var cancellation = TestContext.Current.CancellationToken;
        var (compilation, model, walk) = Walked(chain, header);
        var root = PlanRoot.Of(model.GetTypeInfo(walk.Root, cancellation).Type, compilation)!;
        var types = new PlanTypes(compilation, root.Element);
        var stages = ImmutableArray.CreateBuilder<Stage>();
        PlanAttempt? stopped = null;
        for (var index = 0; stopped is null && index < walk.Links.Length - 1; index++)
        {
            stopped = PlanBuilder.AddStage(model, walk.Links[index], types, stages, cancellation);
        }

        return ([.. stages.Select(stage => stage with { Location = Nowhere })], stopped);
    }
}

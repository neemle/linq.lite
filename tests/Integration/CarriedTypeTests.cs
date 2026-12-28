using LinqLite.Emit;
using LinqLite.Oracle;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CarriedTypeTests
{
    private const string Throwing =
        "Where(x => x.V < 3 ? H.Hit(true) : throw new InvalidOperationException(\"row\")).";

    private static readonly CarriedKind[] Kinds =
    [
        CarriedKind.Anonymous, CarriedKind.AnonymousOfATypeParameter, CarriedKind.FileLocalClass,
        CarriedKind.FileLocalStruct, CarriedKind.PrivateClass, CarriedKind.PrivateStruct,
        CarriedKind.GenericOfAPrivateType, CarriedKind.NestedInAGenericOfAPrivateType, CarriedKind.Dynamic,
    ];

    private static readonly OperatorKind[] Straight =
        [OperatorKind.Where, OperatorKind.WhereIndexed, OperatorKind.Skip, OperatorKind.Take];

    private static readonly CarriedKind[] Named =
        [CarriedKind.Class, CarriedKind.Struct, CarriedKind.AnonymousOfOneProperty];

    private static readonly OperatorKind[] Wrapping =
        [OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat];

    private static readonly OperatorKind[] Mapping = [OperatorKind.Select, OperatorKind.SelectIndexed];

    // Sum has no overload for dynamic; every other terminal binds with a dynamic element.
    private static readonly string[] OverDynamicResults =
    [
        "Count()", "Count(v => H.Hit(v > 2))", "LongCount()", "Any()", "Any(v => H.Hit(v > 2))",
        "All(v => H.Hit(v < 4))", "ToList()", "ToArray()", "First()", "First(v => H.Hit(v > 2))", "FirstOrDefault()",
        "FirstOrDefault(v => H.Hit(v > 9))", "Last()", "Last(v => H.Hit(v < 5))", "LastOrDefault()",
        "LastOrDefault(v => H.Hit(v > 9))", "Single()", "Single(v => H.Hit(v == 3))", "SingleOrDefault()",
        "SingleOrDefault(v => H.Hit(v > 3))", "ElementAt(1)", "ElementAtOrDefault(9)", "Contains<dynamic>(3)",
        "Aggregate((t, v) => t * 3 + v)", "Aggregate(1, (t, v) => t * 3 + v)",
        "Aggregate(1, (t, v) => t * 3 + v, t => \"r\" + t)", "ToHashSet()", "ToDictionary(v => (int)v)",
        "ToDictionary(v => (int)v, v => v)", "SequenceEqual(H.Seen(new dynamic[] { 2, 3 }))", "Min()", "Max()",
    ];

    public static TheoryData<string> Names => NamesOf(Kinds);

    public static TheoryData<string> NamedRoots => NamesOf(Named);

    private static IEnumerable<CarriedRow> Failing =>
        from root in CorpusRoots.All
        from call in new[] { "Count()", "ToList()", "First(x => x.V > 2)" }
        select new CarriedRow(root, Throwing + call);

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryChainWithoutASelectIsInterceptedAndAnswersAsSystemLinq(string name) =>
        AssertIntercepted(Kind(name), [.. CarriedRow.Over(Straight), .. Failing]);

    [Theory]
    [MemberData(nameof(NamedRoots))]
    public void ASelectToAnAnonymousTypeIsInterceptedAndAnswersAsSystemLinq(string name) => AssertIntercepted(
        Named.Single(kind => kind.Name == name),
        [.. CarriedRow.Over([.. Mapping, .. Straight]).Where(row => row.Chain.Contains("Select(")), .. Mapped]);

    [Theory]
    [MemberData(nameof(Names))]
    public void ARootTypeHiddenByASelectIsInterceptedAndAnswersAsSystemLinq(string name) => AssertIntercepted(
        Kind(name), [.. Behind("Select(x => H.Made((int)x.V)).")]);

    [Theory]
    [MemberData(nameof(NamedRoots))]
    public void AnIntermediateTypeHiddenByASecondSelectIsInterceptedAndAnswersAsSystemLinq(string name) =>
        AssertIntercepted(
            Named.Single(kind => kind.Name == name),
            [
                .. Behind("Select(x => new { W = x }).Select(y => H.Made(y.W.V))."),
                .. Behind("Where(x => H.Hit(x.V != 2)).Select(x => new { x.V, S = \"s\" }).Select(y => y.V)."),
            ]);

    [Theory]
    [MemberData(nameof(Names))]
    public void ACarriedAccumulatorBehindSkipTakeOrAnIndexLinkWhereTheRootIsHiddenIsIntercepted(string name) =>
        AssertIntercepted(Kind(name), [.. CarriedRow.Windowed]);

    [Theory]
    [MemberData(nameof(NamedRoots))]
    public void ACarriedAccumulatorOrResultBehindASelectIsInterceptedAndAnswersAsSystemLinq(string name) =>
        AssertIntercepted(Named.Single(kind => kind.Name == name), [.. Folded]);

    [Theory]
    [InlineData("private nested class")]
    [InlineData("private nested struct")]
    [InlineData("file-local class")]
    [InlineData("file-local struct")]
    public void ASelectToATypeTheFileCannotFindIsInterceptedAndAnswersAsSystemLinq(string name)
    {
        var hidden = Kind(name);
        var kind = CarriedKind.Class with
        {
            Declarations = CarriedKind.Class.Declarations + "\n" + hidden.Declarations,
        };

        AssertIntercepted(kind, [.. Hiding]);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void AnItemOrAnOperandOfACarriedTypeIsInterceptedAndAnswersAsSystemLinq(string name)
    {
        var late = name == CarriedKind.Dynamic.Name;
        var rows = late ? [] : CarriedRow.Over(Wrapping).Where(OneOnTheRoot).ToList();
        var direct =
            from root in CorpusRoots.All
            from chain in late
                ? new[] { "Append<dynamic>((object)one).ToList()", "Concat(l).Count()", "Concat(a).ToList()" }
                : ["Concat(l).Count()", "Concat(H.Listed(all)).ToList()", "Concat(a).ToList()"]
            select new CarriedRow(root, chain);

        AssertIntercepted(Kind(name), [.. rows, .. direct]);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ASetADictionaryOrAComparisonOfACarriedTypeIsInterceptedAndAnswersAsSystemLinq(string name) =>
        AssertIntercepted(
            Kind(name),
            [
                .. CarriedRow.Stored,
                .. CorpusRoots.All.Select(root => new CarriedRow(root, "ToDictionary(x => x.V % 2)")),
            ]);

    [Fact]
    public void AnItemOrAnOperandAheadOfAnIndexedSelectIsInterceptedAndAnswersAsSystemLinq()
    {
        var rows =
            from root in CorpusRoots.All
            from chain in new[]
            {
                "Append(H.Made(one)).Select((x, i) => x.V + i).ToList()",
                "Concat(a).Select((x, i) => x).Where(x => H.Hit(x.V > 1)).ToArray()",
                "Concat(H.Listed(all)).Select((x, i) => x.V + i).Count()",
            }
            select new CarriedRow(root, chain);

        AssertIntercepted(CarriedKind.AnonymousOfOneProperty, [.. rows]);
    }

    [Fact]
    public void AChainThatIsBoundStaticallyOverDynamicIsInterceptedAndAnswersAsSystemLinq()
    {
        var rows =
            from root in CorpusRoots.All
            from chain in new[]
            {
                "Where(x => x.Missing).Count()", "Select(x => x.Missing).ToList()", "Select(x => x.V).ToList()",
                "Select(x => x.V).Where(x => x > 1).First()", "Where(x => x.V > 1).Select(x => x.V + 1).ToArray()",
                "Select(x => x.V).Contains<dynamic>(3L)", "Select(x => x.V).Contains<dynamic>(3)",
                "Select(x => x.V).Aggregate((t, x) => t + x)",
            }
            select new CarriedRow(root, chain);

        AssertIntercepted(CarriedKind.Dynamic, [.. rows]);
    }

    [Fact]
    public void ASelectFromAWritableTypeToDynamicIsInterceptedAndAnswersAsSystemLinq()
    {
        var rows =
            from root in CorpusRoots.All
            from call in new[] { "ToList()", "First()", "Count(x => x > 2)", "Contains<dynamic>(3L)" }
            select new CarriedRow(root, "Select(x => (dynamic)x.V).Where(x => H.Hit(x > 1))." + call);

        AssertIntercepted(CarriedKind.Class, [.. rows]);
    }

    [Fact]
    public void EveryTerminalOverADynamicResultIsInterceptedAndAnswersAsSystemLinq()
    {
        var rows =
            from root in CorpusRoots.All
            from path in new[] { "Select(x => (dynamic)x.V).", "Select(x => (dynamic)x.V).Where(x => H.Hit(x > 1))." }
            from call in OverDynamicResults
            select new CarriedRow(root, path + call);

        AssertIntercepted(CarriedKind.Class, [.. rows]);
    }

    [Fact]
    public void ASelectToAnAnonymousTypeThatHoldsATupleIsInterceptedAndAnswersAsSystemLinq() => AssertIntercepted(
        CarriedKind.Class,
        [.. CorpusRoots.All.Select(root => new CarriedRow(
            root, "Where(x => x.V > 1).Where(x => x.V > 2).Select(x => new { V = (x.V, 2) }).Last()"))]);

    [Fact]
    public void AParameterThatAllowsARefStructInsideTheElementTypeIsIntercepted()
    {
        const string source = """
            using System;
            using System.Linq;

            Console.WriteLine(G.Run<int>([x => x, x => x + 1]));
            Console.WriteLine(G.Run<ReadOnlySpan<char>>([x => x.Length]));

            static class G
            {
                public static int Run<T>(Func<T, int>[] all) where T : allows ref struct =>
                    all.Where(one => one is not null).ToList().Count;
            }
            """;

        Assert.Equal(2, Parity.InterceptorCount(Parity.Intercepted(source)));
    }

    [Theory]
    [InlineData("Where(x => x.V > 1).Count()")]
    [InlineData("Where(x => x.V > 1).ToList()")]
    [InlineData("Select(x => x).First(x => x.V > 1)")]
    [InlineData("Select(x => x.V).Sum()")]
    public void ATypeWhoseFullNameTwoReferencesDeclareIsInterceptedAndTheConsumerBuilds(string chain)
    {
        const string row = "namespace Shared { public sealed class Row { public int V => 3; } }";
        var holder = Harness.Library(
            row + " namespace Holder { public static class Rows { "
                + "public static Shared.Row[] Array() => new[] { new Shared.Row() }; "
                + "public static System.Collections.Generic.List<Shared.Row> List() => new() { new Shared.Row() }; } }",
            "HolderLibrary");
        var other = Harness.Library(row, "OtherLibrary");

        foreach (var root in new[] { "Array", "List" })
        {
            var source = "using System.Linq;\n\nSystem.Console.WriteLine(Holder.Rows." + root + "()." + chain + ");\n";

            var sites = Harness.Reported(source, holder, other)
                .Where(diagnostic => diagnostic.Id != ReportDescriptors.SummaryId).ToList();

            Assert.Equal(ReportDescriptors.InterceptedId, Assert.Single(sites).Id);
            Assert.Empty(Harness.Build(source, generatorsOn: false, holder, other));
            Assert.Empty(Harness.Build(source, generatorsOn: true, holder, other));
        }
    }

    [Fact]
    public void ACarrierTheTerminalNamesNeedsNoInterface()
    {
        var source = CarriedPrograms.Of(
            CarriedKind.Class,
            [new CarriedRow(RootKind.List, "Where(x => x.V > 1).Select(x => new { x.V }).ToList()")]);

        var generated = Assert.Single(Parity.Intercepted(source).GeneratedSources);

        Assert.DoesNotContain("interface", generated, StringComparison.Ordinal);
        Assert.Contains("Carrier<global::Row, T1>", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void AProgramWhoseOnlyChainIsOverAnAnonymousTypeCompilesAndNamesNoTypeOfTheConsumer()
    {
        var source = CarriedPrograms.Of(
            CarriedKind.Anonymous, [new CarriedRow(RootKind.Array, "Where(x => x.V > 1).Count()")]);

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.Equal(2, Parity.InterceptorCount(result));
        Assert.DoesNotContain("nonymous", Assert.Single(result.GeneratedSources), StringComparison.Ordinal);
    }

    // A generic site takes one item or operand on its root: a second one stays System.Linq's.
    private static bool OneOnTheRoot(CarriedRow row) => new[] { "Append(", "Prepend(", "Concat(" }
        .Sum(link => row.Chain.Split(link).Length - 1) == 1;

    private static IEnumerable<CarriedRow> Mapped =>
        from root in CorpusRoots.All
        from chain in new[]
        {
            "Select(x => x.V).Select(x => \"t\" + x).Select(x => new { V = x.Length }).ToArray()",
            "Where(x => x.V > 1).Where(x => x.V > 2).Select(x => new { V = x.V * 2 }).Last()",
            "Select(x => (x.V, 2)).Where(x => x.V > 2).Select(x => new { V = x.V }).Skip(1).Take(1).ToList()",
            "Select(x => x.V > 2 ? throw new InvalidOperationException() : new { x.V }).ToList()",
            "Select(x => new { x.V }).Aggregate(1, (t, x) => t + x.V, t => t > 0 ? throw new FormatException() : t)",
        }
        select new CarriedRow(root, chain);

    private static IEnumerable<CarriedRow> Hiding =>
        from root in CorpusRoots.All
        from path in new[] { string.Empty, "Where(x => x.V != 2).", "Skip(1)." }
        from call in new[] { "Count()", "ToList()", "ToArray()", "First()", "Contains(new Hidden(3))" }
        select new CarriedRow(root, path + "Select(x => new Hidden(x.V)).Where(x => H.Hit(x.V > 1))." + call);

    private static IEnumerable<CarriedRow> Behind(string path) => CarriedRow.Behind(path).Concat(
        CorpusRoots.All.Select(root => new CarriedRow(
            root, path + "Aggregate(1, (t, v) => t * 3 + v, t => t > 9 ? throw new FormatException() : t)")));

    private static IEnumerable<CarriedRow> Folded =>
        from root in CorpusRoots.All
        from path in new[] { string.Empty, "Where(x => H.Hit(x.V != 2)).", "Skip(1)." }
        from link in new[] { string.Empty, "Skip(1).", "Where(x => H.Hit(x.V > 1))." }
        from call in new[]
        {
            "Aggregate(H.Made(new { S = 0 }), (t, x) => H.Made(new { S = t.S + x.V }))",
            "Aggregate(H.Made(new { S = 0 }), (t, x) => new { S = t.S + x.V }, t => H.Made(new { R = t.S }))",
            "Aggregate(0, (t, x) => t + x.V, t => t > 5 ? throw new FormatException() : new { R = t })",
        }
        select new CarriedRow(root, path + "Select(x => new { x.V })." + link + call);

    private static TheoryData<string> NamesOf(IEnumerable<CarriedKind> kinds)
    {
        var data = new TheoryData<string>();
        foreach (var kind in kinds)
        {
            data.Add(kind.Name);
        }

        return data;
    }

    private static CarriedKind Kind(string name) => Kinds.Single(kind => kind.Name == name);

    private static void AssertIntercepted(CarriedKind kind, IReadOnlyCollection<CarriedRow> rows)
    {
        var source = CarriedPrograms.Of(kind, rows);
        var run = Harness.Report(source);

        Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        Assert.Null(run.Result.Failure);
        var chains = ReportReader.Chains(run.Report).ToList();
        Assert.Equal(rows.Count, chains.Count);
        Assert.All(chains, chain => Assert.Equal(
            (ReportDescriptors.InterceptedId, string.Empty, chain.Chain), (chain.Id, chain.Reason, chain.Chain)));
    }
}

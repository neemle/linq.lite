using LinqLite.Emit;
using LinqLite.Generator;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class FrameworkNameTests
{
    private static readonly string[] Chains =
    [
        "STSTSK", "WWWWWW", "WTSTSK",
        .. EmitterPlans.Chains, "", "K", "SK", "KW", "KWS", "SKW", "SKWS", "KK", "A", "P",
        "T", "ST", "KT", "WK", "WT", "SWK", "SWT", "WWK", "WWT", "WWSK", "WWST", "KWK", "KWT",
        "R", "WR",
    ];

    private static readonly string[] Generated = ["R", "RS", "RW", "RSW", "E", "ES", "EW", "ESW",
        "RK", "RT", "RSKT", "RWKT", "EK", "ET", "ESKT", "EKSTWK"];

    // The lists the front end guards are checked against what the emitter writes for every shape of a table plan.
    [Fact]
    public void EveryNameTheGeneratedCodeCanBindIsOneTheFrontEndGuards()
    {
        var tuples = TupleDocuments().ToList();
        Assert.NotEmpty(tuples);
        var compilation = Harness.Compiled(
            [.. Documents(), .. GeneratedDocuments(), .. tuples]).Output;

        // One model a tree for both questions, so that the tree is bound once.
        var models = compilation.SyntaxTrees.Select(tree => compilation.GetSemanticModel(tree)).ToList();
        var named = models.SelectMany(DecoyTypes.Referred)
            .Select(FullName)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.NotEmpty(named);
        var missing = named.Except(FrameworkNames.All).ToList();
        Assert.True(missing.Count == 0, "not guarded: " + string.Join(" ", missing));
        var open = models.SelectMany(Open).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        Assert.True(open.Count == 0, "open to a consumer: " + string.Join("\n", open));
    }

    // The links that work in a framework collection, which the table plans above do not all reach.
    private const string Collecting = """
        using System.Collections.Generic;
        using System.Linq;

        var values = new[] { 1, 2, 3 };
        var other = new List<int> { 2 };
        System.Console.WriteLine(values.Where(x => x > 0).ToHashSet().Count);
        System.Console.WriteLine(values.Where(x => x > 0).ToDictionary(x => x).Count);
        System.Console.WriteLine(values.Where(x => x > 0).Distinct().Count());
        System.Console.WriteLine(values.Where(x => x > 0).ElementAt(^1));
        System.Console.WriteLine(values.GroupBy(x => x % 2).Count());
        System.Console.WriteLine(values.Join(other, x => x, y => y, (x, y) => x + y).Sum());
        System.Console.WriteLine(values.Where(x => x > 0).Max());
        System.Console.WriteLine(values.Except(other).Count());
        System.Console.WriteLine(values.Intersect(other).Sum());
        System.Console.WriteLine(values.Union(other).Count());
        System.Console.WriteLine(values.ExceptBy(other, x => (byte)x).Count());
        System.Console.WriteLine(values.IntersectBy(other, x => (byte)x).Sum());
        System.Console.WriteLine(values.UnionBy(other, x => x % 2).Count());
        System.Console.WriteLine(values.DistinctBy(x => x % 2).Sum());
        """;

    [Fact]
    public void TheCollectionsALinkWorksInAreGuarded()
    {
        var output = Harness.Generate([Collecting]).Output;

        var named = output.SyntaxTrees.Where(tree => tree.FilePath.EndsWith(".g.cs", StringComparison.Ordinal))
            .SelectMany(tree => DecoyTypes.Referred(output.GetSemanticModel(tree)))
            .Select(FullName)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        Assert.Contains("System.Collections.Generic.HashSet`1", named);
        Assert.Contains("System.Collections.Generic.Queue`1", named);
        Assert.Contains("System.Math", named);
        Assert.Empty(named.Except(FrameworkNames.All));
        var open = output.SyntaxTrees.Where(tree => tree.FilePath.EndsWith(".g.cs", StringComparison.Ordinal))
            .SelectMany(tree => Open(output.GetSemanticModel(tree)))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        Assert.Empty(open);
    }

    [Fact]
    public void NoGeneratedDocumentDeclaresAnImplicitlyTypedLocal()
    {
        var documents = Documents().Concat(TupleDocuments()).ToList();

        Assert.NotEmpty(documents);
        Assert.All(documents, document => Assert.DoesNotContain(Names(document), name => name.IsVar));
    }

    private static IEnumerable<IdentifierNameSyntax> Names(string document) =>
        Harness.Parse(document).GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>();

    // Every other way a name of the consumer's could be bound: an unqualified name, an attribute, a namespace on the
    // way to a type, and an extension method, which any namespace in scope could supply.
    private static IEnumerable<string> Open(SemanticModel model)
    {
        var nodes = model.SyntaxTree.GetRoot().DescendantNodes().ToList();
        var names = nodes.OfType<SimpleNameSyntax>().Select(name => OpenName(model, name)).OfType<string>();

        // The alias of the location attribute: FrameworkShadowTests shows that no consumer type competes with it.
        var attributes = nodes.OfType<AttributeSyntax>().Select(attribute => attribute.Name.ToString())
            .Where(written => written != "InterceptsLocation"
                && !written.StartsWith("global::", StringComparison.Ordinal))
            .Select(written => "attribute " + written);

        // An import is guarded when the names written without a namespace are looked for in it.
        var imports = nodes.OfType<UsingDirectiveSyntax>().Where(import => import.Alias is null)
            .Select(import => import.Name!.ToString().Replace("global::", string.Empty, StringComparison.Ordinal))
            .Where(imported => !FrameworkNames.Rivals.Any(name =>
                name.StartsWith(imported + ".", StringComparison.Ordinal)))
            .Select(imported => "import " + imported);

        return names.Concat(attributes).Concat(imports);
    }

    private static string? OpenName(SemanticModel model, SimpleNameSyntax name) =>
        model.GetSymbolInfo(name).Symbol switch
        {
            IMethodSymbol { ReducedFrom: { } extension } when !Own(extension) =>
                "extension " + extension.ToDisplayString(),
            INamespaceSymbol { IsGlobalNamespace: false } space when !Guarded(space.ToDisplayString()) =>
                "namespace " + space.ToDisplayString(),
            INamedTypeSymbol type when Unlisted(name, type) => "unqualified " + type.MetadataName,
            _ => null,
        };

    private static bool Unlisted(SimpleNameSyntax name, INamedTypeSymbol type) =>
        !Own(type) && Unqualified(name) && !name.IsNint
        && !FrameworkNames.Unqualified.Contains(type.MetadataName);

    private static bool Own(ISymbol symbol) => symbol.Locations.Any(location => location.IsInSource);

    private static bool Unqualified(SimpleNameSyntax name) => name.Parent switch
    {
        QualifiedNameSyntax qualified => qualified.Right != name,
        MemberAccessExpressionSyntax access => access.Name != name,
        AliasQualifiedNameSyntax aliased => aliased.Name != name,
        MemberBindingExpressionSyntax => false,
        _ => true,
    };

    private static bool Guarded(string space) =>
        space.StartsWith(Emitter.GeneratedNamespace.Split('.')[0], StringComparison.Ordinal)
        || FrameworkNames.All.Any(name => name.StartsWith(space + ".", StringComparison.Ordinal));

    [Theory]
    [InlineData("System.Runtime.InteropServices", "CollectionsMarshal",
        "values.Where(x => x > 0).ToList().Count")]
    [InlineData("System.Buffers", "ArrayPool<T>", "values.Where(x => x > 0).ToList().Count")]
    [InlineData("System", "ArgumentNullException", "values.Where(x => x > 0).Count()")]
    [InlineData("System.Runtime.InteropServices", "ImmutableCollectionsMarshal", "values.Where(x => x > 0).Count()")]
    public void AConsumerThatDeclaresAGuardedFrameworkTypeKeepsItsChainsOnSystemLinq(
        string space,
        string type,
        string chain)
    {
        var source = Source(space, type, chain);

        var refused = Assert.Single(Harness.Report(source).Report, d => d.Id == ReportDescriptors.RefusedId);

        Assert.Equal("ReservedNameTaken", refused.Properties[ReportDescriptors.ReasonProperty]);
        Assert.Empty(Harness.Build(source, generatorsOn: true));
        Parity.Untouched(source);
    }

    [Fact]
    public void AConsumerTypeInAFrameworkNamespaceThatTheGeneratedCodeDoesNotNameLeavesTheChainIntercepted()
    {
        var source = Source("System.Runtime.InteropServices", "Elsewhere", "values.Where(x => x > 0).ToList().Count");

        Assert.Single(Harness.Report(source).Report, d => d.Id == ReportDescriptors.InterceptedId);
    }

    [Theory]
    [InlineData("Neemle.LinqLite.Generated.Own", "EqualityComparer<T>")]
    [InlineData("Neemle.LinqLite.Generated.Own.P0", "ArgumentNullException")]
    public void AConsumerTypeThatWouldHideAnImportOfAGeneratedDocumentIsReserved(string space, string type)
    {
        var source = Source(space, type, "values.Where(x => x > 0).Contains(1)");

        var refused = Assert.Single(Harness.Report(source).Report, d => d.Id == ReportDescriptors.RefusedId);

        Assert.Equal("ReservedNameTaken", refused.Properties[ReportDescriptors.ReasonProperty]);
    }

    [Fact]
    public void AConsumerThatSeesSystemLinqThroughAnAliasOnlyKeepsItsChainsOnSystemLinq()
    {
        const string source = "extern alias linq;\nusing linq::System.Linq;\n\nint[] values = { 1, 2 };\n"
            + "System.Console.WriteLine(values.Where(x => x > 0).Count());\n";

        var refused = Assert.Single(
            Harness.ReportedBehind("linq", "System.Linq", source), d => d.Id == ReportDescriptors.RefusedId);

        Assert.Equal("ReservedNameTaken", refused.Properties[ReportDescriptors.ReasonProperty]);
    }

    [Fact]
    public void AConsumerAttributeNamedAsTheShortFormOfInlineArrayDoesNotBreakTheBuild()
    {
        const string source = """
            using System.Linq;

            int[] values = { 1, 2 };
            System.Console.WriteLine(values.Where(x => x > 0).ToList().Count);

            namespace System.Runtime.CompilerServices
            {
                internal sealed class InlineArray : global::System.Attribute
                {
                    public InlineArray(object value) { }
                }
            }
            """;

        Assert.Empty(Harness.Build(source, generatorsOn: true));
    }

    private static string Source(string space, string type, string chain) =>
        "using System.Linq;\n\nint[] values = { 1, 2 };\nglobal::System.Console.WriteLine(" + chain + ");\n\n"
        + "namespace " + space + "\n{\n    internal static class " + type + " { }\n}\n";

    private static string FullName(INamedTypeSymbol type)
    {
        var outer = type.OriginalDefinition;
        while (outer.ContainingType is { } containing)
        {
            outer = containing;
        }

        return outer.ContainingNamespace.ToDisplayString() + "." + outer.MetadataName;
    }

    // Two sites of one shape where the shape is shared, so the code that only a later site has is written too.
    internal static IEnumerable<string> Documents(LanguageForm language = LanguageForm.Current) =>
        from root in CorpusRoots.All
        from terminal in TerminalForms.Tabled
        from chain in Chains
        from plan in Plans(chain, terminal).Select(plan => plan with { Root = root, Language = language })
        where Emitter.Check(plan).Accepted
        select Emitter.ShareKey(plan) is null
            ? Emitter.Emit([plan]).Render()
            : Emitter.Emit([plan, plan]).Render();

    private static IEnumerable<string> GeneratedDocuments() =>
        from terminal in TerminalForms.Tabled
        from chain in Generated
        let plan = EmitterPlans.Build(chain, terminal)
        where Emitter.Check(plan).Accepted
        select Emitter.Emit([plan, plan]).Render();

    // The tuple is what a Select returns: 2 to 8 elements, named or not.
    private static IEnumerable<string> TupleDocuments() =>
        from length in Enumerable.Range(2, 7)
        from named in new[] { false, true }
        from terminal in new[] { TerminalKind.ToArray, TerminalKind.ToList }
        let element = "(" + string.Join(", ", Enumerable.Range(1, length).Select(at => named ? "int N" + at : "int"))
            + ")"
        let plan = Tupled(element, terminal)
        where Emitter.Check(plan).Accepted
        select Emitter.Emit([plan]).Render();

    private static ChainPlan Tupled(string element, TerminalKind terminal)
    {
        var map = new Stage(OperatorKind.Select, ArgumentKind.Delegate, "global::System.Func<int, " + element + ">",
            element, EmitterPlans.At(0));
        var result = terminal == TerminalKind.ToList
            ? "global::System.Collections.Generic.List<" + element + ">"
            : TerminalForms.ResultType(terminal, element);
        return new ChainPlan(RootKind.Array, "int", [map], new Terminal(terminal, result, EmitterPlans.At(1), []), []);
    }

    private static IEnumerable<ChainPlan> Plans(string chain, TerminalKind terminal) =>
        chain.Contains('K') || chain.Contains('R')
            ? [EmitterPlans.Build(chain, terminal)]
            : [EmitterPlans.Build(chain, terminal), EmitterPlans.Generic(chain, terminal)];
}

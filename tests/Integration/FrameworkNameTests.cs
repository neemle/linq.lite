using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class FrameworkNameTests
{
    private static readonly string[] Chains =
        [.. EmitterPlans.Chains, "", "K", "SK", "KW", "KWS", "SKW", "SKWS", "KK", "A", "P"];

    // The list the front end guards is checked against what the emitter writes for every shape of a table plan.
    [Fact]
    public void EveryFrameworkTypeTheGeneratedCodeNamesIsOneTheFrontEndGuards()
    {
        var compilation = Harness.Compiled(Documents().ToList()).Output;

        var named = compilation.SyntaxTrees.SelectMany(tree => DecoyTypes.Referred(compilation, tree))
            .Select(FullName)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.NotEmpty(named);
        var missing = named.Except(FrameworkNames.All).ToList();
        Assert.True(missing.Count == 0, "not guarded: " + string.Join(" ", missing));
    }

    [Theory]
    [InlineData("System.Runtime.InteropServices", "CollectionsMarshal",
        "values.Where(x => x > 0).ToList().Count")]
    [InlineData("System.Buffers", "ArrayPool<T>", "values.Where(x => x > 0).ToList().Count")]
    [InlineData("System", "ArgumentNullException", "values.Where(x => x > 0).Count()")]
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
    private static IEnumerable<string> Documents() =>
        from root in Enum.GetValues<RootKind>()
        from terminal in Enum.GetValues<TerminalKind>()
        from chain in Chains
        from plan in Plans(chain, terminal).Select(plan => plan with { Root = root })
        where Emitter.Check(plan).Accepted
        select Emitter.ShareKey(plan) is null
            ? Emitter.Emit([plan]).Render()
            : Emitter.Emit([plan, plan]).Render();

    private static IEnumerable<ChainPlan> Plans(string chain, TerminalKind terminal) => chain.Contains('K')
        ? [EmitterPlans.Build(chain, terminal)]
        : [EmitterPlans.Build(chain, terminal), EmitterPlans.Generic(chain, terminal)];
}

using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SlotAccessorPlaceTests
{
    private const string Write = "global::System.Threading.Volatile.Write";

    private static readonly string[] Cold = [SlotStripes.Miss, SlotStripes.Return, SlotStripes.Take];

    private static readonly string[] All =
        [SlotStripes.Take, SlotStripes.Put, SlotStripes.Later, SlotStripes.Miss, SlotStripes.Return];

    public static TheoryData<RootKind, bool> Variants() => new()
    {
        { RootKind.Array, false },
        { RootKind.Array, true },
        { RootKind.List, false },
        { RootKind.List, true },
    };

    [Theory]
    [MemberData(nameof(Variants))]
    public void OnlyTheColdAccessorsReadTheThreadId(RootKind root, bool generic)
    {
        foreach (var document in Documents(root, generic))
        {
            var readers = Methods(document)
                .Where(method => method.ToString().Contains("CurrentManagedThreadId", StringComparison.Ordinal))
                .ToList();

            Assert.NotEmpty(readers);
            Assert.All(readers, method =>
            {
                Assert.Contains(Plain(method.Identifier.Text), Cold);
                Assert.Contains("NoInlining", method.AttributeLists.ToString(), StringComparison.Ordinal);
            });
        }
    }

    [Theory]
    [InlineData("WS", 2)]
    [InlineData("WSW", 3)]
    [InlineData("WSWSW", 2)]
    public void AThinMethodOfASharedLayoutNamesTheAccessorOfItsPlaceOnceInEachArm(string chain, int sites)
    {
        foreach (var kind in TerminalForms.Tabled.Where(kind => !TerminalForms.ThrowsFromItsLoop(kind)))
        {
            var plan = EmitterPlans.Build(chain, kind);
            var thin = Methods(Parse(Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render()))
                .Where(method => method.AttributeLists.ToString()
                    .Contains("InterceptsLocation", StringComparison.Ordinal))
                .ToList();

            Assert.Equal(sites * (chain.Length + 1), thin.Count);
            for (var place = 0; place < thin.Count; place++)
            {
                var stage = place % (chain.Length + 1);
                var expected = stage == 0 ? SlotStripes.Take
                    : stage < chain.Length ? SlotStripes.Later
                    : SlotStripes.Put;
                AssertNamesOnce(thin[place], expected);
            }
        }
    }

    [Theory]
    [InlineData("WS", 2)]
    [InlineData("S", 3)]
    public void EverySiteOfASumHoldsItsOwnLoop(string chain, int sites)
    {
        var plan = EmitterPlans.Build(chain, TerminalKind.Sum);
        var thin = Methods(Parse(Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render()))
            .Where(method => method.AttributeLists.ToString()
                .Contains("InterceptsLocation", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(sites * (chain.Length + 1), thin.Count);
        Assert.All(
            thin.Where((_, place) => place % (chain.Length + 1) == chain.Length),
            terminal => Assert.Contains(terminal.DescendantNodes(), node =>
                node is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax));
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void EveryPutAccessorIsReadByOnePutOrHandedToOneBody(RootKind root, bool generic)
    {
        foreach (var method in Documents(root, generic).SelectMany(Methods))
        {
            foreach (var call in Calls(method).Where(call => Name(call) == SlotStripes.Put))
            {
                var argument = call.FirstAncestorOrSelf<ArgumentSyntax>()!;
                var taker = Assert.IsType<InvocationExpressionSyntax>(argument.Parent!.Parent);

                Assert.True(
                    taker.Expression.ToString() == Write
                        || call.FirstAncestorOrSelf<StatementSyntax>() is ReturnStatementSyntax,
                    taker.ToString());
            }
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void ABodyThatReceivesTheSlotPutsIntoItAndReleasesThroughNoOtherMethod(RootKind root, bool generic)
    {
        var bodies = Documents(root, generic).SelectMany(Methods).Where(method => method.ParameterList.Parameters
            .Any(parameter => parameter.Identifier.Text == ChainShape.SlotName)).ToList();

        Assert.NotEmpty(bodies);
        // A carrier of several objects releases by handing the slot it was given on to its own Release.
        var handed = "ref " + ChainShape.SlotName;
        Assert.All(bodies, body => Assert.DoesNotContain(
            Calls(body),
            call => All.Contains(Name(call))
                || (Name(call) == StepClass.Release && call.ArgumentList.Arguments.ToString() != handed)));
    }

    private static void AssertNamesOnce(MethodDeclarationSyntax thin, string expected)
    {
        var named = Calls(thin).Where(call => All.Contains(Name(call))).ToList();
        var compact = Tests(thin, "IsSizeOptimized").SingleOrDefault();

        Assert.All(named, call => Assert.Equal(expected, Name(call)));
        bool Compact(SyntaxNode node) => compact is not null && compact.Span.Contains(node.Span);
        var jits = Tests(thin, "IsDynamicCodeSupported").ToList();
        AssertOnce([.. named.Where(call => !Compact(call))], jits.SingleOrDefault(test => !Compact(test)));
        if (named.Any(Compact))
        {
            AssertOnce([.. named.Where(Compact)], jits.SingleOrDefault(Compact));
        }
    }

    // The arm of the size-optimised System.Linq and the other arm each name the accessor, once per JIT arm.
    private static void AssertOnce(IReadOnlyCollection<InvocationExpressionSyntax> named, IfStatementSyntax? jit)
    {
        if (jit is null)
        {
            Assert.Single(named);
            return;
        }

        Assert.Equal(2, named.Count);
        Assert.Single(named, call => jit.Span.Contains(call.Span));
    }

    private static IEnumerable<IfStatementSyntax> Tests(SyntaxNode node, string condition) =>
        node.DescendantNodes().OfType<IfStatementSyntax>()
            .Where(test => test.Condition.ToString().EndsWith(condition, StringComparison.Ordinal));

    private static IEnumerable<SyntaxNode> Documents(RootKind root, bool generic)
    {
        foreach (var kind in TerminalForms.Tabled)
        {
            foreach (var chain in EmitterPlans.Chains)
            {
                var plan = generic ? EmitterPlans.Generic(chain, kind) : EmitterPlans.Build(chain, kind);
                plan = plan with { Root = root };
                if (Emitter.Check(plan).Accepted)
                {
                    yield return Parse(Emitter.Emit(plan).Render());
                }
            }
        }
    }

    private static SyntaxNode Parse(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    private static IEnumerable<MethodDeclarationSyntax> Methods(SyntaxNode node) =>
        node.DescendantNodes().OfType<MethodDeclarationSyntax>();

    private static IEnumerable<InvocationExpressionSyntax> Calls(SyntaxNode node) =>
        node.DescendantNodes().OfType<InvocationExpressionSyntax>();

    private static string Name(InvocationExpressionSyntax call) => Plain(call.Expression switch
    {
        MemberAccessExpressionSyntax member => member.Name.Identifier.Text,
        SimpleNameSyntax name => name.Identifier.Text,
        _ => string.Empty,
    });

    private static string Plain(string name) => name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
}

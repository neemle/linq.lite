using System.Text.RegularExpressions;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayEmissionTests
{
    public static TheoryData<string> Chains()
    {
        var data = new TheoryData<string>();
        foreach (var chain in EmitterPlans.Chains)
        {
            data.Add(chain);
        }

        return data;
    }

    public static TheoryData<string> GenericChains() => new(["W", "S", "WS", "SW", "SS", "WSW"]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void ConcretePlanRendersToSourceWithoutSyntaxErrors(string chain)
    {
        AssertRendersCleanly(EmitterPlans.Build(chain, TerminalKind.ToArray));
    }

    [Theory]
    [MemberData(nameof(GenericChains))]
    public void GenericPlanRendersToSourceWithoutSyntaxErrors(string chain)
    {
        AssertRendersCleanly(EmitterPlans.Generic(chain, TerminalKind.ToArray));
    }

    [Theory]
    [MemberData(nameof(Chains))]
    public void ConcretePlanHasOneInterceptorPerLinkAndTheTerminalReturnsTheArrayOfTheLastElement(string chain)
    {
        var plan = EmitterPlans.Build(chain, TerminalKind.ToArray);

        var terminal = Terminal(Render(plan));

        Assert.Equal(plan.Stages.Length + 1, Interceptors(Render(plan)).Count);
        var last = plan.Stages.Length == 0 ? plan.ElementType : plan.Stages[^1].ResultElementType;
        Assert.Equal(last + "[]", terminal.ReturnType.ToString());
    }

    [Theory]
    [MemberData(nameof(GenericChains))]
    public void GenericPlanReturnsTheArrayOfTheLastTypeParameter(string chain)
    {
        var plan = EmitterPlans.Generic(chain, TerminalKind.ToArray);

        var terminal = Terminal(Render(plan));

        Assert.Equal(plan.Stages.Length + 1, Interceptors(Render(plan)).Count);
        Assert.Matches(@"^T\d\[\]$", terminal.ReturnType.ToString());
    }

    [Theory]
    [MemberData(nameof(Chains))]
    public void ATerminalThatGetsNoCarrierReturnsTheSharedEmptyArrayAndNeverCallsSystemLinq(string chain)
    {
        var plan = EmitterPlans.Build(chain, TerminalKind.ToArray);

        var terminals = TerminalMethods(Render(plan));

        var answer = Assert.Single(EmptyAnswers(terminals));
        Assert.Matches(@"^global::System\.Array\.Empty<[^>]+>\(\)$", answer);
        Assert.DoesNotContain(
            terminals.SelectMany(Calls),
            call => call.Contains("Enumerable", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(GenericChains))]
    public void AGenericTerminalThatGetsNoCarrierAnswersTheEmptyArrayOfItsLastTypeParameter(string chain)
    {
        var plan = EmitterPlans.Generic(chain, TerminalKind.ToArray);
        var text = Render(plan);

        var element = Terminal(text).ReturnType.ToString()[..^2];

        var answer = Assert.Single(EmptyAnswers(TerminalMethods(text)));
        Assert.Equal("global::System.Array.Empty<" + element + ">()", answer);
    }

    [Theory]
    [InlineData(TerminalKind.Count, false)]
    [InlineData(TerminalKind.CountPredicate, false)]
    [InlineData(TerminalKind.Sum, false)]
    [InlineData(TerminalKind.Any, false)]
    [InlineData(TerminalKind.AnyPredicate, false)]
    [InlineData(TerminalKind.AllPredicate, false)]
    [InlineData(TerminalKind.FirstOrDefault, false)]
    [InlineData(TerminalKind.FirstOrDefaultPredicate, false)]
    [InlineData(TerminalKind.LastOrDefault, false)]
    [InlineData(TerminalKind.LastOrDefaultPredicate, false)]
    [InlineData(TerminalKind.SingleOrDefault, false)]
    [InlineData(TerminalKind.SingleOrDefaultPredicate, false)]
    [InlineData(TerminalKind.ElementAtOrDefault, false)]
    [InlineData(TerminalKind.Contains, false)]
    [InlineData(TerminalKind.ToList, false)]
    [InlineData(TerminalKind.First, true)]
    [InlineData(TerminalKind.FirstPredicate, true)]
    [InlineData(TerminalKind.Last, true)]
    [InlineData(TerminalKind.LastPredicate, true)]
    [InlineData(TerminalKind.Single, true)]
    [InlineData(TerminalKind.SinglePredicate, true)]
    [InlineData(TerminalKind.ElementAt, true)]
    public void ATerminalThatGetsNoCarrierThrowsByItselfOnlyWhenSystemLinqCanThrowForIt(
        TerminalKind kind,
        bool canThrow)
    {
        // Two sites: the interceptors then hold the path without a carrier alone, and the walk is shared.
        var plan = EmitterPlans.Build("WS", kind);
        var terminals = TerminalMethods(Emitter.Emit([plan, plan]).Render(), kind);

        Assert.NotEmpty(terminals);
        Assert.DoesNotContain(
            terminals.SelectMany(Calls),
            call => call.Contains("Enumerable", StringComparison.Ordinal));
        var interceptors = terminals.Where(method => method.AttributeLists.Count > 0).ToList();
        Assert.NotEmpty(interceptors);
        Assert.Equal(
            canThrow,
            interceptors.SelectMany(method => method.DescendantNodes().OfType<ThrowStatementSyntax>())
                .Any(raise => !raise.ToString().Contains("ArgumentNullException", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("S", false)]
    [InlineData("SS", false)]
    [InlineData("W", true)]
    [InlineData("WS", true)]
    [InlineData("SW", true)]
    public void OnlyAChainWithAWhereStageBuffersAndTheBuilderHoldsOnlyTheArrayFinish(string chain, bool buffered)
    {
        var plan = EmitterPlans.Build(chain, TerminalKind.ToArray);
        var text = Render(plan);

        Assert.Equal(
            buffered,
            TerminalMethods(text).Any(method => method.ToString().Contains("ListBuilders", StringComparison.Ordinal)));
        var methods = Methods(text);
        Assert.Contains("CopyTo", methods);
        Assert.Contains("ToArray", methods);
        Assert.DoesNotContain("ToList", methods);
    }

    // The conversion of an inline array to a span, and its indexer, are C# 12: a consumer on C# 11 compiles calls.
    [Theory]
    [InlineData("S", TerminalKind.ToArray)]
    [InlineData("WS", TerminalKind.ToArray)]
    [InlineData("WS", TerminalKind.ToList)]
    public void TheBuilderTakesItsSpansByCallsAndConvertsNoInlineArray(string chain, TerminalKind kind)
    {
        var root = Parse(Render(EmitterPlans.Build(chain, kind)));

        Assert.DoesNotContain(
            root.DescendantNodes().OfType<CastExpressionSyntax>(),
            cast => cast.Type.ToString().StartsWith("global::System.Span<", StringComparison.Ordinal));
        var made = root.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(call => call.Expression.ToString().EndsWith("MemoryMarshal.CreateSpan", StringComparison.Ordinal))
            .Select(call => call.ArgumentList.Arguments[1].ToString()).ToList();
        Assert.Contains("8", made);
        Assert.Equal(3, made.Count(length => length == "27"));
    }

    private static List<string> Methods(string text) =>
        [.. Parse(text).DescendantNodes().OfType<MethodDeclarationSyntax>().Select(method => method.Identifier.Text)];

    [Theory]
    [InlineData("W")]
    [InlineData("WS")]
    public void TheBufferedListAndTheBufferedArrayShareOneCopyingMember(string chain)
    {
        var list = Render(EmitterPlans.Build(chain, TerminalKind.ToList));
        var array = Render(EmitterPlans.Build(chain, TerminalKind.ToArray));

        Assert.Equal(1, Count(list, "private void CopyTo("));
        Assert.Equal(1, Count(array, "private void CopyTo("));
    }

    [Fact]
    public void ToArrayAnswersEveryStateTheSameWalkAsToList()
    {
        foreach (var state in UnitTable.States.Where(state => state.Answer(TerminalKind.ToList) is not null))
        {
            Assert.Equal(TerminalEmission.FusedToArray, state.Answer(TerminalKind.ToArray));
            Assert.Equal(state.Walk(TerminalKind.ToList), state.Walk(TerminalKind.ToArray));
        }
    }

    [Fact]
    public void TheRootsAnswerNoToArrayAndABareChainIsNotAccepted()
    {
        Assert.Null(UnitTable.ArrayRoot.Answer(TerminalKind.ToArray));
        Assert.Null(UnitTable.ListRoot.Answer(TerminalKind.ToArray));
        Assert.False(Emitter.Check(EmitterPlans.Build(string.Empty, TerminalKind.ToArray)).Accepted);
    }

    [Fact]
    public void TheNameToArrayIsATerminalMethodWithNoArgument()
    {
        Assert.Contains("ToArray", TerminalForms.Methods);
        Assert.True(TerminalForms.TryForm(TerminalArgumentForm.None, "ToArray", out var kind));
        Assert.Equal(TerminalKind.ToArray, kind);
        Assert.Equal("ToArray", TerminalForms.Method(kind));
        Assert.Equal("(int a, string? b)[]", TerminalForms.ResultType(kind, "(int a, string? b)"));
    }

    private static string Render(ChainPlan plan) => Emitter.Emit(plan).Render();

    private static void AssertRendersCleanly(ChainPlan plan)
    {
        var document = Emitter.Emit(plan);

        Assert.Empty(document.Validate());
        var tree = CSharpSyntaxTree.ParseText(document.Render(), new CSharpParseOptions(LanguageVersion.Latest));
        Assert.DoesNotContain(tree.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
    }

    private static SyntaxNode Parse(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    // The calls of the path of the generated code; the stand-down under the size-optimised System.Linq is not one.
    private static IEnumerable<string> Calls(SyntaxNode node) =>
        node.DescendantNodes(child => child is not IfStatementSyntax guard
                || guard.Condition.ToString() != "Mode.IsSizeOptimized")
            .OfType<InvocationExpressionSyntax>().Select(call => call.Expression.ToString());

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    private static List<MethodDeclarationSyntax> Interceptors(string text) => Parse(text)
        .DescendantNodes().OfType<MethodDeclarationSyntax>().Where(method => method.AttributeLists.Count > 0
            && method.AttributeLists.Any(list => list.ToString().Contains("InterceptsLocation")))
        .ToList();

    private static List<MethodDeclarationSyntax> TerminalMethods(
        string text,
        TerminalKind kind = TerminalKind.ToArray) =>
        Parse(text).DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(method => Regex.IsMatch(method.Identifier.Text, "^" + kind + "[0-9]+(_[0-9]+)?$"))
            .ToList();

    private static IEnumerable<string> EmptyAnswers(IEnumerable<MethodDeclarationSyntax> methods) => methods
        .SelectMany(method => method.DescendantNodes().OfType<ReturnStatementSyntax>())
        .Select(statement => statement.Expression!.ToString())
        .Where(answer => answer.Contains("Array.Empty", StringComparison.Ordinal));

    private static MethodDeclarationSyntax Terminal(string text) =>
        Parse(text).DescendantNodes().OfType<MethodDeclarationSyntax>()
            .First(method => Regex.IsMatch(method.Identifier.Text, "^ToArray[0-9]+(_0)?$")
                && method.Parent is ClassDeclarationSyntax { Identifier.Text: "Interceptors" });
}

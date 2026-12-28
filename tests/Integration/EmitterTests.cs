using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmitterTests
{
    public static TheoryData<string, TerminalKind> ConcretePlans
    {
        get
        {
            var data = new TheoryData<string, TerminalKind>();
            foreach (var chain in EmitterPlans.Chains)
            {
                data.Add(chain, TerminalKind.Count);
                data.Add(chain, TerminalKind.Sum);
                data.Add(chain, TerminalKind.ToList);
            }

            return data;
        }
    }

    public static TheoryData<string> GenericPlans => new(["W", "WW", "WWW"]);

    [Theory]
    [MemberData(nameof(ConcretePlans))]
    public void ConcretePlanRendersToSourceWithoutSyntaxErrors(string chain, TerminalKind terminal)
    {
        AssertRendersCleanly(EmitterPlans.Build(chain, terminal));
    }

    [Theory]
    [MemberData(nameof(GenericPlans))]
    public void GenericPlanRendersToSourceWithoutSyntaxErrors(string chain)
    {
        AssertRendersCleanly(EmitterPlans.Generic(chain));
    }

    [Theory]
    [MemberData(nameof(ConcretePlans))]
    public void ConcretePlanHasOneInterceptorPerLinkAndOneCarrier(string chain, TerminalKind terminal)
    {
        AssertOneInterceptorPerLinkAndOneCarrier(EmitterPlans.Build(chain, terminal));
    }

    [Theory]
    [MemberData(nameof(GenericPlans))]
    public void GenericPlanHasOneInterceptorPerLinkAndOneCarrier(string chain)
    {
        AssertOneInterceptorPerLinkAndOneCarrier(EmitterPlans.Generic(chain));
    }

    [Fact]
    public void EveryLinkInterceptsItsOwnLocationExactlyOnce()
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.Count);

        var text = Render(plan);

        foreach (var data in plan.Stages.Select(s => s.Location.Data).Append(plan.Terminal.Location.Data))
        {
            Assert.Single(text.Split("\"" + data + "\"").Skip(1));
        }
    }

    [Fact]
    public void InterceptsLocationAttributeIsDeclaredOnceAsFileLocalInItsNamespace()
    {
        var root = Parse(Render(EmitterPlans.Build("WS", TerminalKind.Sum)));

        var declaration = Assert.Single(root.DescendantNodes().OfType<ClassDeclarationSyntax>(),
            c => c.Identifier.Text == "InterceptsLocationAttribute");
        Assert.Contains(declaration.Modifiers, m => m.IsKind(SyntaxKind.FileKeyword));
        Assert.Equal("System.Runtime.CompilerServices",
            Assert.IsType<NamespaceDeclarationSyntax>(declaration.Parent).Name.ToString());
    }

    [Fact]
    public void CarrierAndInterceptorClassAreFileLocalInAChildOfTheGeneratedNamespace()
    {
        var root = Parse(Render(EmitterPlans.Build("WS", TerminalKind.Count)));

        var declarations = new[] { "Carrier", "Interceptors" }.Select(name => Assert.Single(
            root.DescendantNodes().OfType<ClassDeclarationSyntax>(), c => c.Identifier.Text == name));
        foreach (var declaration in declarations)
        {
            Assert.Contains(declaration.Modifiers, m => m.IsKind(SyntaxKind.FileKeyword));
            var scope = Assert.IsType<NamespaceDeclarationSyntax>(declaration.Parent).Name.ToString();
            Assert.StartsWith(Emitter.GeneratedNamespace + ".", scope, StringComparison.Ordinal);
            Assert.DoesNotContain('.', scope[(Emitter.GeneratedNamespace.Length + 1)..]);
        }
    }

    [Fact]
    public void CarrierHoldsOneStaticFreeSlotAndNoThreadStatic()
    {
        var root = Parse(Render(EmitterPlans.Build("WS", TerminalKind.Count)));

        Assert.DoesNotContain(
            root.DescendantNodes().OfType<FieldDeclarationSyntax>(),
            f => f.AttributeLists.Any(l => l.ToString().Contains("ThreadStatic")));
        var slots = root.DescendantNodes().OfType<FieldDeclarationSyntax>()
            .Where(f => f.Declaration.Variables.Any(
                v => v.Identifier.Text.StartsWith("s_free", StringComparison.Ordinal)))
            .ToLookup(f => ((ClassDeclarationSyntax)f.Parent!).Identifier.Text.StartsWith("Wide"));
        var slot = Assert.Single(slots[false]);
        Assert.Contains(slot.Modifiers, m => m.IsKind(SyntaxKind.StaticKeyword));
        Assert.Equal(8, slots[true].Count());
    }

    [Fact]
    public void CarrierImplementsOneSequenceInterfacePerDistinctElementType()
    {
        var root = Parse(Render(EmitterPlans.Build("WS", TerminalKind.Count)));

        var carrier = root.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Single(c => c.Identifier.Text == "Carrier");
        var bases = carrier.BaseList!.Types.Select(t => t.ToString()).ToArray();

        Assert.Equal(["IEnumerable<int>", "IEnumerable<string>"], bases);
    }

    [Fact]
    public void GenericCarrierAndInterceptorsAreGenericInTheirOwnTypeParametersOnly()
    {
        var root = Parse(Render(EmitterPlans.Generic("WW")));

        var carrier = root.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Single(c => c.Identifier.Text == "Carrier");
        Assert.Equal("T0", Assert.Single(carrier.TypeParameterList!.Parameters).Identifier.Text);
        Assert.Empty(carrier.ConstraintClauses);
        var interceptors = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(m => m.AttributeLists.Any(l => l.ToString().Contains("InterceptsLocation"))).ToList();
        Assert.Equal(3, interceptors.Count);
        Assert.All(
            interceptors,
            m => Assert.Equal("T0", Assert.Single(m.TypeParameterList!.Parameters).Identifier.Text));
        Assert.All(interceptors, m => Assert.Empty(m.ConstraintClauses));
    }

    [Fact]
    public void SumChecksArithmeticAndCountDoesNotSum()
    {
        var sum = Render(EmitterPlans.Build("WS", TerminalKind.Sum));
        var count = Render(EmitterPlans.Build("WS", TerminalKind.Count));

        Assert.Contains("sum = checked(sum + value1);", sum);
        Assert.Contains("count = checked(count + 1);", count);
        Assert.DoesNotContain("sum = ", count);
    }

    [Fact]
    public void CountCallsTheLastSelectorAndDiscardsItsValue()
    {
        var text = Render(EmitterPlans.Build("SS", TerminalKind.Count));

        Assert.Contains("string value0 = select0(items[position]);", text);
        Assert.Contains("select1(value0);", text);
        Assert.DoesNotContain("value1", text);
    }

    // The only site of a shape names its slot accessor; a shared body takes the slot by reference.
    [Theory]
    [InlineData(1, "Volatile.Write(ref Home0(), chain);")]
    [InlineData(2, "Volatile.Write(ref slot, chain);")]
    public void TerminalReleasesTheCarrierBeforeItRunsUserCode(int sites, string released)
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.Count);

        var text = Emitter.Emit([.. Enumerable.Repeat(plan, sites)]).Render();

        var release = text.IndexOf(released, StringComparison.Ordinal);
        Assert.True(release >= 0);
        Assert.True(release < text.IndexOf("for (", StringComparison.Ordinal));
    }

    [Fact]
    public void BareRootWithATerminalIsRefused()
    {
        var plan = EmitterPlans.Build(string.Empty, TerminalKind.Count);

        Assert.Throws<ArgumentException>(() => Emitter.Emit(plan));
    }

    [Fact]
    public void SumOfAnotherElementTypeIsNotEmitted()
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Sum);
        var longs = plan with { ElementType = "long", Stages = [plan.Stages[0] with { ResultElementType = "long" }] };

        Assert.Throws<NotSupportedException>(() => Emitter.Emit(longs));
    }

    [Fact]
    public void EmittingTwiceGivesTheSameText()
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.Count);

        Assert.Equal(Render(plan), Render(plan));
    }

    private static string Render(ChainPlan plan) => Emitter.Emit(plan).Render();

    private static SyntaxNode Parse(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    private static void AssertRendersCleanly(ChainPlan plan)
    {
        var document = Emitter.Emit(plan);

        Assert.Empty(document.Validate());
        var tree = CSharpSyntaxTree.ParseText(document.Render(), new CSharpParseOptions(LanguageVersion.Latest));
        Assert.DoesNotContain(tree.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
    }

    private static void AssertOneInterceptorPerLinkAndOneCarrier(ChainPlan plan)
    {
        var root = Parse(Render(plan));

        var interceptors = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(m => m.AttributeLists.Any(l => l.Attributes.Any(a => a.Name.ToString() == "InterceptsLocation")))
            .ToList();
        Assert.Equal(plan.Stages.Length + 1, interceptors.Count);
        Assert.Single(root.DescendantNodes().OfType<ClassDeclarationSyntax>(), c => c.Identifier.Text == "Carrier");
    }
}

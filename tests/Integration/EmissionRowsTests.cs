using System.Text.RegularExpressions;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmissionRowsTests
{
    // Beside the chains of Where and Select: the window, the window over a select, the skip-takes over a flat where, an
    // enumerable where and a second partition, a select over a skip-take, the wrappers, a wrapper behind and ahead of a
    // where or a select, two index forms, Range, Repeat.
    private static readonly string[] Structural =
    [
        "K", "SK", "WK", "SWK", "KWK", "WKS", "A", "P", "AP", "C", "CL", "AC", "LP", "WA", "SA", "AS", "X", "Y", "R",
        "RS", "E", "ES",
    ];

    private static readonly TerminalEmission[] Listed =
    [
        TerminalEmission.ListedElementAt, TerminalEmission.ListedLastMatch, TerminalEmission.ListedLastOrDefaultMatch,
    ];

    private static IEnumerable<EmissionRequirement> Flags(TerminalEmission emission) =>
        Enum.GetValues<EmissionRequirement>().Where(flag => flag != EmissionRequirement.None
            && EmissionRequirements.Of(emission)!.Value.HasFlag(flag));

    private static IEnumerable<(TerminalEmission Emission, TerminalKind Terminal, string Chain)> Plans()
    {
        foreach (var emission in Enum.GetValues<TerminalEmission>())
        {
            foreach (var terminal in TerminalForms.Tabled)
            {
                foreach (var chain in EmitterPlans.Chains.Concat(Structural))
                {
                    var (root, links) = EmitterPlans.Rooted(chain);
                    var fold = UnitTable.Fold(root, links.Select(Operator), terminal);
                    if (fold.State?.Answer(terminal) == emission)
                    {
                        yield return (emission, terminal, chain);
                    }
                }
            }
        }
    }

    public static TheoryData<TerminalEmission, TerminalKind, string> MeetingPlans()
    {
        var data = new TheoryData<TerminalEmission, TerminalKind, string>();
        foreach (var (emission, terminal, chain) in Plans())
        {
            data.Add(emission, terminal, chain);
        }

        return data;
    }

    public static TheoryData<TerminalEmission, TerminalKind, string, EmissionRequirement> BrokenPlans()
    {
        var data = new TheoryData<TerminalEmission, TerminalKind, string, EmissionRequirement>();
        foreach (var (emission, terminal, chain) in Plans())
        {
            foreach (var flag in Flags(emission).Where(flag => Breakable(flag, chain)))
            {
                data.Add(emission, terminal, chain, flag);
            }
        }

        return data;
    }

    // Both are broken by a Skip ahead of an open chain with a Select, and no Skip opens ahead of an Append.
    private static bool Breakable(EmissionRequirement flag, string chain) =>
        flag is not (EmissionRequirement.ClosedOverWindow or EmissionRequirement.SteppedSelects)
        || (chain.Contains('S') && !chain.Contains('A'));

    [Fact]
    public void EveryEmissionHasARowAndAnEmissionOutsideTheEnumHasNone()
    {
        Assert.All(Enum.GetValues<TerminalEmission>(), emission => Assert.NotNull(EmissionRequirements.Of(emission)));
        Assert.Null(EmissionRequirements.Of(Enum.GetValues<TerminalEmission>().Max() + 1));
        Assert.Null(EmissionRequirements.Of((TerminalEmission)(-1)));
    }

    [Fact]
    public void EveryEmissionIsTheAnswerOfSomeStateAndSomeChainOfTheHandBuiltPlans()
    {
        // The reducing terminals have no hand-built plan: ReducingTerminalTests compiles them from source. A call over
        // a collection root has none either, as a hand-built plan has no collection: its state answers below.
        var planned = Enum.GetValues<TerminalEmission>().Except(Listed)
            .Except([TerminalEmission.FusedReduce, TerminalEmission.WrappedCall]);
        Assert.Empty(planned.Except(Plans().Select(plan => plan.Emission)));

        var wrapped = UnitTable.Fold(RootKind.Collection, [OperatorKind.Append], TerminalKind.Count).State!;
        Assert.Equal(TerminalEmission.WrappedCall, wrapped.Answer(TerminalKind.Count));

        var listed = UnitTable.Start(RootKind.Listed);
        Assert.Equal(Listed, Enum.GetValues<TerminalKind>().Select(kind => listed.Answer(kind)!.Value)
            .Intersect(Listed).Order());
    }

    [Theory]
    [MemberData(nameof(MeetingPlans))]
    public void PlanThatMeetsEveryRequirementOfItsRowIsAccepted(
        TerminalEmission emission,
        TerminalKind terminal,
        string chain)
    {
        var result = Emitter.Check(EmitterPlans.Build(chain, terminal));

        Assert.True(result.Accepted);
        Assert.Equal(emission, result.State!.Answer(terminal));
    }

    [Theory]
    [MemberData(nameof(BrokenPlans))]
    public void PlanThatBreaksOneRequirementOfItsRowIsRefusedAtTheTerminal(
        TerminalEmission emission,
        TerminalKind terminal,
        string chain,
        EmissionRequirement broken)
    {
        var plan = EmitterPlans.Build(chain, terminal);
        var breaking = Break(plan, broken);
        var result = Emitter.Check(breaking);

        Assert.Equal(emission, Emitter.Check(plan).State!.Answer(terminal));
        Assert.False(result.Accepted);
        Assert.Equal(RefusalReason.TerminalNotEmitted, result.Refusal);
        Assert.Equal(breaking.Stages.Length, result.FailingLink);
    }

    [Fact]
    public void EveryTerminalKindIsFoundByItsMethodNameInTheMapOfItsForm()
    {
        foreach (var terminal in TerminalForms.Tabled)
        {
            var method = TerminalForms.Method(terminal);
            var found = TerminalForms.TryForm(TerminalForms.Argument(terminal), method, out var kind);

            Assert.True(found);
            Assert.Equal(terminal, kind);
            Assert.Contains(method, TerminalForms.Methods);
        }
    }

    [Fact]
    public void EveryMethodNameIsTheNameOfSomeTerminalKind()
    {
        var names = Enum.GetValues<TerminalKind>().Select(TerminalForms.Method).ToHashSet();

        Assert.Equal(names, TerminalForms.Methods.ToHashSet());
    }

    [Fact]
    public void ATerminalKindOutsideTheEnumTakesNoPredicateAndReturnsNoBool()
    {
        var outside = Enum.GetValues<TerminalKind>().Max() + 1;

        Assert.False(TerminalForms.TakesPredicate(outside));
        Assert.False(TerminalForms.ReturnsBool(outside));
        Assert.Equal(outside.ToString(), TerminalForms.Method(outside));
    }

    [Fact]
    public void GenericLayoutReturnsTheResultTheHandBuiltPlanDeclares()
    {
        foreach (var terminal in TerminalForms.Tabled)
        {
            var plan = new[] { "W", "S" }.Select(chain => EmitterPlans.Generic(chain, terminal))
                .First(candidate => Emitter.Check(candidate).Accepted);
            var declared = TerminalResult(plan, terminal);

            var marked = TerminalForms.ResultType(terminal, "x") == "x?" ? "?" : string.Empty;
            // The layout breaks a long type over lines, so the two are compared as types, not as written text.
            var expected = Regex.Replace(plan.Terminal.ResultType, @"\bT\b", "T0") + marked;
            Assert.Equal(SyntaxFactory.ParseTypeName(expected).NormalizeWhitespace().ToString(), declared);
        }
    }

    private static string TerminalResult(ChainPlan plan, TerminalKind terminal)
    {
        var root = CSharpSyntaxTree.ParseText(Emitter.Emit(plan).Render()).GetRoot();
        var name = terminal.ToString();
        var interceptors = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(method => method.AttributeLists.ToString().Contains("InterceptsLocation", StringComparison.Ordinal));

        return interceptors.Single(method => method.Identifier.Text.StartsWith(name, StringComparison.Ordinal)
            && Regex.IsMatch(method.Identifier.Text[name.Length..], @"^\d+(_\d+)?$"))
            .ReturnType.NormalizeWhitespace().ToString();
    }

    private static OperatorKind Operator(char letter) => letter switch
    {
        'W' => OperatorKind.Where,
        'S' => OperatorKind.Select,
        'A' => OperatorKind.Append,
        'P' => OperatorKind.Prepend,
        'C' or 'L' => OperatorKind.Concat,
        'X' => OperatorKind.WhereIndexed,
        'Y' => OperatorKind.SelectIndexed,
        _ => OperatorKind.Skip,
    };

    private static ChainPlan Break(ChainPlan plan, EmissionRequirement flag) => flag switch
    {
        _ when NeedsArguments(flag) => plan with { Terminal = plan.Terminal with { Arguments = [] } },
        EmissionRequirement.SteppedSelects => plan with
        {
            Stages = [Skipped(plan), .. plan.Stages],
            TypeParameters = [new TypeParameter("TOpen")],
        },
        EmissionRequirement.ClosedOverWindow => plan with
        {
            Stages = [Skipped(plan), .. plan.Stages],
            TypeParameters = [new TypeParameter("TOpen")],
            Terminal = plan.Terminal with { ResultType = "TOpen" },
        },
        EmissionRequirement.IntResult or EmissionRequirement.BoolResult =>
            plan with { Terminal = plan.Terminal with { ResultType = "string" } },
        EmissionRequirement.IntLastElement => WithLastElement(plan, "long"),
        EmissionRequirement.LastElementResult or EmissionRequirement.NullableLastElementResult =>
            plan with { Terminal = plan.Terminal with { ResultType = "long" } },
        _ => throw new ArgumentOutOfRangeException(nameof(flag), flag, "no way to break this requirement"),
    };

    private static Stage Skipped(ChainPlan plan) => new(
        OperatorKind.Skip, ArgumentKind.Count, "int", plan.ElementType, plan.Terminal.Location);

    private static bool NeedsArguments(EmissionRequirement flag) =>
        flag is EmissionRequirement.PredicateArgument or EmissionRequirement.IndexArgument
            or EmissionRequirement.ValueArgument or EmissionRequirement.FormArguments;

    private static ChainPlan WithLastElement(ChainPlan plan, string element)
    {
        if (plan.Stages.Length == 0)
        {
            return plan with { ElementType = element };
        }

        var last = plan.Stages[^1] with { ResultElementType = element };
        return plan with { Stages = [.. plan.Stages.Take(plan.Stages.Length - 1), last] };
    }
}

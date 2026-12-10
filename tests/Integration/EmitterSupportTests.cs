using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmitterSupportTests
{
    public static TheoryData<string, TerminalKind> EmittedPlans
    {
        get
        {
            var data = new TheoryData<string, TerminalKind>();
            foreach (var chain in EmitterPlans.Chains)
            {
                data.Add(chain, TerminalKind.Count);
                data.Add(chain, TerminalKind.Sum);
            }

            return data;
        }
    }

    public static TheoryData<string> RootElements => new(["(int, string)", "(int a, string b)", "global::System.Collections.Generic.List<(int, int)>", "int[,]", "string[,,]", "int[][,]"]);

    [Theory]
    [MemberData(nameof(EmittedPlans))]
    public void EmittedPlanIsAcceptedWithItsUnit(string chain, TerminalKind terminal)
    {
        var result = Emitter.Check(EmitterPlans.Build(chain, terminal));

        Assert.True(result.Accepted);
        Assert.NotNull(result.State);
        Assert.Null(result.Refusal);
    }

    [Theory]
    [InlineData("WW")]
    [InlineData("W")]
    public void GenericWhereCountPlanIsAccepted(string chain)
    {
        Assert.True(Emitter.Check(EmitterPlans.Generic(chain)).Accepted);
    }

    [Theory]
    [InlineData("SW", 1)]
    [InlineData("WSW", 2)]
    [InlineData("", 0)]
    public void PlanOutsideTheUnitTableIsRefusedAtTheFailingLink(string chain, int failingLink)
    {
        var result = Emitter.Check(EmitterPlans.Build(chain, TerminalKind.Count));

        Assert.False(result.Accepted);
        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(failingLink, result.FailingLink);
    }

    [Theory]
    [InlineData("W")]
    [InlineData("S")]
    [InlineData("WS")]
    [InlineData("WW")]
    [InlineData("SS")]
    public void ToListIsAcceptedForEveryStateWithAnAnswer(string chain)
    {
        var result = Emitter.Check(EmitterPlans.Build(chain, TerminalKind.ToList));

        Assert.True(result.Accepted);
    }

    [Fact]
    public void ToListOnTheBareRootIsRefusedAtTheTerminal()
    {
        var result = Emitter.Check(EmitterPlans.Build(string.Empty, TerminalKind.ToList));

        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(0, result.FailingLink);
    }

    [Fact]
    public void GenericPlanWithToListIsRefusedAtTheRoot()
    {
        var plan = EmitterPlans.Generic("W");

        var result = Emitter.Check(plan with { Terminal = new Terminal(TerminalKind.ToList, "global::System.Collections.Generic.List<T>", EmitterPlans.At(1)) });

        Assert.Equal(RefusalReason.GenericPlanNotEmitted, result.Refusal);
        Assert.Equal(-1, result.FailingLink);
    }

    [Fact]
    public void SumOverAnotherElementTypeIsRefusedAtTheTerminal()
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Sum);
        var longs = plan with { ElementType = "long", Stages = [plan.Stages[0] with { ResultElementType = "long" }] };

        var result = Emitter.Check(longs);

        Assert.Equal(RefusalReason.TerminalNotEmitted, result.Refusal);
        Assert.Equal(1, result.FailingLink);
    }

    [Fact]
    public void GenericPlanWithASelectIsRefusedAtTheSelect()
    {
        var plan = EmitterPlans.Generic("W");
        var select = new Stage(OperatorKind.Select, "global::System.Func<T, T>", "T", EmitterPlans.At(1));

        var result = Emitter.Check(plan with { Stages = [plan.Stages[0], select] });

        Assert.Equal(RefusalReason.GenericPlanNotEmitted, result.Refusal);
        Assert.Equal(1, result.FailingLink);
    }

    [Fact]
    public void GenericPlanWithTwoTypeParametersIsRefusedAtTheRoot()
    {
        var plan = EmitterPlans.Generic("W");

        var result = Emitter.Check(plan with { TypeParameters = [.. plan.TypeParameters, new TypeParameter("U", [])] });

        Assert.Equal(RefusalReason.GenericPlanNotEmitted, result.Refusal);
        Assert.Equal(-1, result.FailingLink);
    }

    [Theory]
    [MemberData(nameof(RootElements))]
    public void RootElementThatRenderCannotCarryIsRefusedAndNothingIsThrown(string element)
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Count);
        var odd = plan with { ElementType = element, Stages = [plan.Stages[0] with { ArgumentType = "global::System.Func<" + element + ", bool>", ResultElementType = element }] };

        var result = Emitter.Check(odd);

        Assert.False(result.Accepted);
        Assert.Equal(RefusalReason.RootElementNotSupported, result.Refusal);
        Assert.Equal(-1, result.FailingLink);
    }

    [Theory]
    [InlineData("int")]
    [InlineData("global::System.Collections.Generic.Dictionary<int, string>")]
    [InlineData("int[]")]
    [InlineData("int[][]")]
    [InlineData("global::System.ValueTuple<int, string>")]
    public void OtherRootElementsAreNotRefusedForTheirShape(string element)
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Count);
        var other = plan with { ElementType = element, Stages = [plan.Stages[0] with { ArgumentType = "global::System.Func<" + element + ", bool>", ResultElementType = element }] };

        Assert.True(Emitter.Check(other).Accepted);
    }

    [Theory]
    [MemberData(nameof(EmittedPlans))]
    public void EmitSucceedsForEveryPlanTheCheckAccepts(string chain, TerminalKind terminal)
    {
        var plan = EmitterPlans.Build(chain, terminal);

        Assert.NotNull(Emitter.Emit(plan));
        Assert.True(Emitter.Check(plan).Accepted);
    }

    [Fact]
    public void EmitThrowsForEveryPlanTheCheckRefuses()
    {
        var plans = new[]
        {
            EmitterPlans.Build("SW", TerminalKind.Count),
            EmitterPlans.Build("W", TerminalKind.Count) with { ElementType = "(int, int)" },
            EmitterPlans.Build("WS", TerminalKind.Count) with { Terminal = new Terminal(TerminalKind.Sum, "long", EmitterPlans.At(2)) },
        };

        foreach (var plan in plans)
        {
            var result = Emitter.Check(plan);

            Assert.False(result.Accepted);
            Assert.ThrowsAny<Exception>(() => Emitter.Emit(plan));
        }
    }

    public static TheoryData<string> UnparsableTexts => new(["", "global::", "int<", "int[", "a b", "Outer<int>.Inner", "(int,", "int>", "<int>", "global::Outer<global::System.Int32>.Inner", "@class", "int??x", "Func<,>"]);

    [Theory]
    [MemberData(nameof(UnparsableTexts))]
    public void UnparsableRootElementIsRefusedAndNothingIsThrown(string element)
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Count);

        var result = Emitter.Check(plan with { ElementType = element });

        Assert.Equal(RefusalReason.RootElementNotSupported, result.Refusal);
        Assert.Equal(-1, result.FailingLink);
    }

    [Theory]
    [MemberData(nameof(UnparsableTexts))]
    public void UnparsableStageTypeIsRefusedAtItsLinkAndNothingIsThrown(string text)
    {
        var plan = EmitterPlans.Build("WW", TerminalKind.Count);

        var argument = Emitter.Check(plan with { Stages = [plan.Stages[0], plan.Stages[1] with { ArgumentType = text }] });
        var result = Emitter.Check(plan with { Stages = [plan.Stages[0] with { ResultElementType = text }, plan.Stages[1]] });

        Assert.Equal(RefusalReason.TypeTextNotSupported, argument.Refusal);
        Assert.Equal(1, argument.FailingLink);
        Assert.Equal(RefusalReason.TypeTextNotSupported, result.Refusal);
        Assert.Equal(0, result.FailingLink);
    }

    [Fact]
    public void UnparsableTerminalResultIsRefusedAtTheTerminal()
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Count);

        var result = Emitter.Check(plan with { Terminal = plan.Terminal with { ResultType = "int<" } });

        Assert.Equal(RefusalReason.TypeTextNotSupported, result.Refusal);
        Assert.Equal(1, result.FailingLink);
    }

    [Fact]
    public void UnparsableConstraintIsRefusedAtTheRoot()
    {
        var plan = EmitterPlans.Generic("W");

        var result = Emitter.Check(plan with { TypeParameters = [new TypeParameter("T", ["class", "Outer<int>.Inner"])] });

        Assert.Equal(RefusalReason.TypeTextNotSupported, result.Refusal);
        Assert.Equal(-1, result.FailingLink);
    }
}

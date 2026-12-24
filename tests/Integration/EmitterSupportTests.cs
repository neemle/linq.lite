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
                data.Add(chain, TerminalKind.CountPredicate);
                data.Add(chain, TerminalKind.AnyPredicate);
                data.Add(chain, TerminalKind.AllPredicate);
            }

            return data;
        }
    }

    public static TheoryData<string> RootElements =>
        new(["(int, string)", "(int a, string b)", "global::System.Collections.Generic.List<(int, int)>", "int[,]",
            "string[,,]", "int[][,]"]);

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
    public void SumOverAnotherElementTypeIsRefusedAtTheTerminal()
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Sum);
        var longs = plan with { ElementType = "long", Stages = [plan.Stages[0] with { ResultElementType = "long" }] };

        var result = Emitter.Check(longs);

        Assert.Equal(RefusalReason.TerminalNotEmitted, result.Refusal);
        Assert.Equal(1, result.FailingLink);
    }

    private static readonly (string Chain, TerminalKind Terminal)[] PlainGenericPlans =
    [
        ("W", TerminalKind.Count),
        ("WW", TerminalKind.ToList),
        ("S", TerminalKind.Count),
        ("S", TerminalKind.Sum),
        ("S", TerminalKind.ToList),
        ("WS", TerminalKind.Count),
        ("WWS", TerminalKind.Sum),
        ("WS", TerminalKind.ToList),
        ("SS", TerminalKind.Count),
        ("SS", TerminalKind.Sum),
        ("SS", TerminalKind.ToList),
        ("WSS", TerminalKind.Count),
        ("WSS", TerminalKind.ToList),
        ("WSSS", TerminalKind.Sum),
        ("SSSS", TerminalKind.ToList),
        ("SW", TerminalKind.Count),
        ("SW", TerminalKind.Sum),
        ("SW", TerminalKind.ToList),
        ("SWW", TerminalKind.Count),
        ("SWS", TerminalKind.Sum),
        ("WSW", TerminalKind.ToList),
        ("SSW", TerminalKind.Sum),
        ("SWSW", TerminalKind.Count),
        ("SWSW", TerminalKind.Sum),
        ("WSWSW", TerminalKind.ToList),
    ];

    private static readonly (string Chain, TerminalKind Terminal)[] PredicateGenericPlans =
    [
        ("W", TerminalKind.CountPredicate),
        ("W", TerminalKind.AnyPredicate),
        ("WW", TerminalKind.AllPredicate),
        ("S", TerminalKind.CountPredicate),
        ("S", TerminalKind.AnyPredicate),
        ("S", TerminalKind.AllPredicate),
        ("WS", TerminalKind.CountPredicate),
        ("SS", TerminalKind.AnyPredicate),
        ("SW", TerminalKind.AllPredicate),
        ("WSSW", TerminalKind.CountPredicate),
        ("SWSW", TerminalKind.AnyPredicate),
    ];

    public static TheoryData<string, TerminalKind> GenericPlans
    {
        get
        {
            var data = new TheoryData<string, TerminalKind>();
            foreach (var (chain, terminal) in PlainGenericPlans.Concat(PredicateGenericPlans))
            {
                data.Add(chain, terminal);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(GenericPlans))]
    public void GenericPlanIsAccepted(string chain, TerminalKind terminal)
    {
        var result = Emitter.Check(EmitterPlans.Generic(chain, terminal));

        Assert.True(result.Accepted);
    }

    [Theory]
    [MemberData(nameof(RootElements))]
    public void ARootElementWithATupleOrARankIsAcceptedAndEmitted(string element)
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Count);
        var odd = plan with
        {
            ElementType = element,
            Stages = [plan.Stages[0] with { ArgumentType = "global::System.Func<" + element + ", bool>",
                ResultElementType = element }]
        };

        Assert.True(Emitter.Check(odd).Accepted);
        Assert.NotEmpty(Emitter.Emit(odd).Render());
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
        var other = plan with
        {
            ElementType = element,
            Stages = [plan.Stages[0] with { ArgumentType = "global::System.Func<" + element + ", bool>",
                ResultElementType = element }]
        };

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
            EmitterPlans.Build(string.Empty, TerminalKind.Count),
            EmitterPlans.Build("W", TerminalKind.Count) with { ElementType = "(int, int" },
            EmitterPlans.Build("WS", TerminalKind.Count) with { Terminal =
                new Terminal(TerminalKind.Sum, "long", EmitterPlans.At(2)) },
        };

        foreach (var plan in plans)
        {
            var result = Emitter.Check(plan);

            Assert.False(result.Accepted);
            Assert.ThrowsAny<Exception>(() => Emitter.Emit(plan));
        }
    }

    public static TheoryData<string> UnparsableTexts =>
        new(["", "global::", "int<", "int[", "a b", "Outer<int>.", "(int,", "int>", "<int>",
            "global::Outer<global::System.Int32>.<int>", "@", "@1", "int??x", "Func<,>", "*", "int*b", "delegate*",
            "delegate*<>", "delegate* native<int>", "delegate* unmanaged[<int>", "delegate* unmanaged[]<int>"]);

    public static TheoryData<string> ReadTexts => new(
    [
        "global::Outer<int>.Inner",
        "global::Outer<int>.Inner<string>.Deep",
        "global::Ns.Outer<(int a, string b)>.Inner[]?[,]",
        "global::System.Collections.Generic.List<int>.Enumerator",
        "global::@event",
        "global::@namespace.@class<global::@struct>.@int",
        "(int @class, global::@event Other)",
        "int*[]",
        "int*[][,]",
        "void**[]",
        "global::Outer<int*[]>.Inner*[]",
        "delegate*<void>[]",
        "delegate*<int, ref readonly string, out (int a, int b), in long*, void>[][]",
        "delegate* unmanaged<int, void>[]",
        "delegate* unmanaged[Cdecl, SuppressGCTransition]<ref int, delegate*<int>, ref int>[]",
        "global::cafe\u0301",
        "global::a\u203Fb",
        "global::\u2160\u0903",
    ]);

    [Theory]
    [MemberData(nameof(ReadTexts))]
    public void ATypeTextIsReadAndWrittenBackAsItWas(string text)
    {
        var plan = EmitterPlans.Build("W", TerminalKind.First, text);

        Assert.Equal(TypeText.Parse(text), TypeText.Parse(" " + text + " "));
        Assert.True(Emitter.Check(plan).Accepted);
        var document = Emitter.Emit(plan).Render();
        // A long type argument list is written over several lines.
        var written = Unspaced(document);
        var held = Unspaced("global::System.Func<" + text + ", bool>? _where0;");
        Assert.Contains(held, written, StringComparison.Ordinal);
        Assert.Contains(Unspaced("IEnumerable<" + text + "> source"), written, StringComparison.Ordinal);
        var lines = document.Split('\n');
        var carrier = Assert.Single(lines, line => line.Contains("class Carrier", StringComparison.Ordinal));
        Assert.Equal(text.Contains('*'), carrier.Contains("unsafe ", StringComparison.Ordinal));
    }

    private static string Unspaced(string text) => string.Concat(text.Where(letter => !char.IsWhiteSpace(letter)));

    [Fact]
    public void TypesThatDifferOnlyInWhatIsNewlyReadHaveKeysOfTheirOwn()
    {
        string[] texts =
        [
            .. ReadTexts.Select(row => row.Data),
            "global::Outer<int>.Other", "global::Outer<long>.Inner", "int**[]", "int*[,][]",
            "delegate* unmanaged<void>[]", "delegate*<int, out string, out (int a, int b), in long*, void>[][]",
        ];

        var keys = texts.Select(text => Emitter.ShareKey(EmitterPlans.Build("W", TerminalKind.First, text)));

        Assert.Equal(texts.Length, keys.Distinct(StringComparer.Ordinal).Count());
    }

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

        var argument = Emitter.Check(plan with
        {
            Stages = [plan.Stages[0],
            plan.Stages[1] with { ArgumentType = text }]
        });
        var result = Emitter.Check(plan with
        {
            Stages = [plan.Stages[0] with { ResultElementType = text },
            plan.Stages[1]]
        });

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

    [Theory]
    [InlineData(TerminalKind.CountPredicate)]
    [InlineData(TerminalKind.AnyPredicate)]
    [InlineData(TerminalKind.AllPredicate)]
    public void APredicateTerminalWithoutItsArgumentIsRefusedAtTheTerminal(TerminalKind kind)
    {
        var plan = EmitterPlans.Build("W", kind);

        var result = Emitter.Check(plan with { Terminal = plan.Terminal with { Arguments = [] } });

        Assert.Equal(RefusalReason.TerminalNotEmitted, result.Refusal);
        Assert.Equal(1, result.FailingLink);
    }

    [Theory]
    [MemberData(nameof(UnparsableTexts))]
    public void AnUnparsablePredicateTypeIsRefusedAtTheTerminalAndNothingIsThrown(string text)
    {
        var plan = EmitterPlans.Build("W", TerminalKind.CountPredicate);

        var argument = new TerminalArgument("predicate", text);

        var result = Emitter.Check(plan with { Terminal = plan.Terminal with { Arguments = [argument] } });

        Assert.Equal(RefusalReason.TypeTextNotSupported, result.Refusal);
        Assert.Equal(1, result.FailingLink);
    }

    [Theory]
    [InlineData(TerminalKind.CountPredicate, "long")]
    [InlineData(TerminalKind.CountPredicate, "bool")]
    [InlineData(TerminalKind.AnyPredicate, "int")]
    [InlineData(TerminalKind.AllPredicate, "long")]
    public void APredicateTerminalWithAResultOfAnotherTypeIsRefusedAtTheTerminal(TerminalKind kind, string result)
    {
        var plan = EmitterPlans.Build("W", kind);

        var checkResult = Emitter.Check(plan with { Terminal = plan.Terminal with { ResultType = result } });

        Assert.Equal(RefusalReason.TerminalNotEmitted, checkResult.Refusal);
        Assert.Equal(1, checkResult.FailingLink);
    }
}

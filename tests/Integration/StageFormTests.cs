using LinqLite.Emit;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Xunit;

namespace LinqLite.Integration.Tests;

// The stage forms of the fused loop: a form for every link, the way out of the walk, scopes and disposals.
public sealed class StageFormTests
{
    [Fact]
    public void EveryLinkAPlanHoldsHasAForm()
    {
        // PlanBuilder writes SkipLast and TakeLast as range links, so no stage of a plan holds either.
        var held = Enum.GetValues<OperatorKind>().Except([OperatorKind.SkipLast, OperatorKind.TakeLast]);

        Assert.All(held, kind => Assert.NotNull(StageForms.Of(kind)));
    }

    [Fact]
    public void LeavingTheWalkBreaksAndUnderAnInnerLoopAlsoSetsTheFlag()
    {
        var flat = Shape(Delegated(OperatorKind.TakeWhile, "bool", 0));
        var nested = Shape(
            Delegated(OperatorKind.SelectMany, "int[]", 0),
            Delegated(OperatorKind.TakeWhile, "bool", 1));
        var flag = Cs.Statement(Cs.Assign(Cs.Id(StageForms.Left), Cs.Literal(true)));

        Assert.Equal([Cs.Break()], StageForms.LeaveWalk(flat, 0));
        Assert.Equal([flag, Cs.Break()], StageForms.LeaveWalk(nested, 1));
        Assert.False(StageForms.Flagged(flat));
        Assert.True(StageForms.Flagged(nested));
    }

    [Fact]
    public void NestedScopesTakeTheRestOfTheBodyAndCloseInnermostFirst()
    {
        List<CsStatement> body = [Named("first")];
        LoopScopes.Open(body, rest => ([Looped("outer", rest)], [Named("afterOuter")]));
        body.Add(Named("second"));
        LoopScopes.Open(body, rest => ([Looped("inner", rest)], [Named("afterInner")]));
        body.Add(Named("third"));

        var (loop, after) = LoopScopes.Closed(body);

        Assert.Equal(
            [Named("first"), Looped("outer", [Named("second"), Looped("inner", [Named("third")])])],
            loop);
        Assert.Equal([Named("afterOuter"), Named("afterInner")], after);
    }

    [Fact]
    public void ACursorIsDisposedInAFinallyAndTheLastOpenedFirst()
    {
        var shape = Shape(Zipped(0), Zipped(1));
        CsStatement[] first = [.. ZipForm.Instance.Locals(shape, 0)];
        CsStatement[] last = [.. ZipForm.Instance.Locals(shape, 1)];

        var walked = ZipForm.Disposed([.. first, .. last], [Named("walk")]);

        Assert.True(ZipForm.HoldsCursors([.. first, .. last]));
        Assert.Contains(first, local => local.Text == "cursor0_0Other");
        Assert.Contains(last, local => local.Text == "cursor1_0Other");
        Assert.Equal(
            [
                .. first,
                Cs.Try(
                    Cs.Body([.. last, Cs.Try(Cs.Body(Named("walk")), null, Cs.Body(Disposal("cursor1_0Other")))]),
                    null,
                    Cs.Body(Disposal("cursor0_0Other"))),
            ],
            walked);
    }

    [Fact]
    public void AChainWithNoCursorIsWalkedWithNoFinally()
    {
        var shape = Shape(Delegated(OperatorKind.Where, "bool", 0), Delegated(OperatorKind.Select, "int", 1));
        CsStatement[] locals = [.. StageForms.Locals(shape, 0)];

        Assert.False(ZipForm.HoldsCursors(locals));
        Assert.Equal([Named("walk")], ZipForm.Disposed([], [Named("walk")]));
    }

    private static CsStatement Named(string name) => Cs.Statement(Cs.Id(name).Call());

    private static CsStatement Looped(string name, List<CsStatement> rest) =>
        Cs.While(Cs.Id(name), Cs.Body([.. rest]));

    // A cursor over an array or a filled list takes no enumerator, so only a taken one is disposed.
    private static CsStatement Disposal(string taken) => Cs.If(
        Cs.Binary(CsOperator.NotEqual, Cs.Id(taken), Cs.Literal(null)),
        Cs.Body(Cs.Statement(Cs.Id(taken).Member("Dispose").Call())));

    private static Stage Delegated(OperatorKind kind, string returned, int at) => new(
        kind, ArgumentKind.Delegate, "global::System.Func<int, " + returned + ">", "int", EmitterPlans.At(at));

    private static Stage Zipped(int at) => new(
        OperatorKind.Zip,
        ArgumentKind.Sequence,
        "global::System.Collections.Generic.IEnumerable<int>",
        "int",
        EmitterPlans.At(at))
    {
        TypeArguments = EquatableArray.From(new[] { "int", "int" }),
    };

    private static ChainShape Shape(params Stage[] stages)
    {
        var terminal = new Terminal(TerminalKind.Count, "int", EmitterPlans.At(stages.Length), []);
        var plan = new ChainPlan(RootKind.Array, "int", [.. stages], terminal, []);
        return new ChainShape(plan, new PlanFold(plan));
    }
}

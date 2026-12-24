using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// TakeWhile ends the walk at the first element refused; SkipWhile asks its predicate only until that one.
internal sealed class WhileForm(bool taking) : IStageForm
{
    public static readonly WhileForm Taking = new(true);

    public static readonly WhileForm Skipping = new(false);

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        if (!taking)
        {
            yield return Cs.Local(Cs.Type("bool"), Passed(stage), Cs.Literal(false));
        }

        if (OperatorTraits.TakesPosition(shape.Plan.Stages[stage].Operator))
        {
            yield return Cs.Local(Cs.Type("int"), Position(stage), Cs.Literal(-1));
        }
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        List<CsStatement> tested = [];
        var predicate = Cs.Id(shape.Local(stage));
        CsExpression call;
        if (OperatorTraits.TakesPosition(shape.Plan.Stages[stage].Operator))
        {
            var position = Cs.Id(Position(stage));
            var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, position, Cs.Literal(1)));
            tested.Add(Cs.Statement(Cs.Assign(position, next)));
            call = predicate.Call(Cs.Id(current), position);
        }
        else
        {
            call = predicate.Call(Cs.Id(current));
        }

        if (taking)
        {
            body.AddRange(tested);
            body.Add(Cs.If(
                Cs.Unary(CsOperator.Not, call), Cs.Body([.. StageForms.LeaveWalk(shape, stage)])));
            return current;
        }

        var passed = Cs.Id(Passed(stage));
        tested.Add(Cs.If(call, Cs.Body(Cs.Continue())));
        tested.Add(Cs.Statement(Cs.Assign(passed, Cs.Literal(true))));
        body.Add(Cs.If(Cs.Unary(CsOperator.Not, passed), Cs.Body([.. tested])));
        return current;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static string Passed(int stage) => "passed" + stage;

    private static string Position(int stage) => "position" + stage;
}

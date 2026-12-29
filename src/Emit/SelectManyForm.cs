using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The rest of the body runs inside a loop over the inner sequence; an array or a list inner needs no enumerator.
internal sealed class SelectManyForm : IStageForm
{
    public static readonly SelectManyForm Instance = new();

    public StageKind Kind => StageKind.FanOut;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        OperatorTraits.TakesPosition(shape.Plan.Stages[stage].Operator)
            ? [Cs.Local(Cs.Type("int"), Position(stage), Cs.Literal(-1))]
            : [];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var selector = Cs.Id(shape.Local(stage));
        CsExpression made;
        if (OperatorTraits.TakesPosition(shape.Plan.Stages[stage].Operator))
        {
            var position = Cs.Id(Position(stage));
            var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, position, Cs.Literal(1)));
            body.Add(Cs.Statement(Cs.Assign(position, next)));
            made = selector.Call(Cs.Id(current), position);
        }
        else
        {
            made = selector.Call(Cs.Id(current));
        }

        var value = "value" + stage;
        var element = shape.Element(stage + 1);
        var link = shape.Plan.Stages[stage];
        var paired = link.Operator is OperatorKind.SelectManyResult or OperatorKind.SelectManyResultIndexed;
        var cursor = new ElementCursor(
            "inner" + stage, paired ? link.TypeArguments[1] : shape.ElementText(stage + 1));
        body.AddRange(cursor.Opened(made));
        var flagged = StageForms.Flagged(shape);
        LoopScopes.Open(body, rest =>
        {
            var taken = cursor.Current();
            if (paired)
            {
                taken = Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current), taken);
            }

            CsStatement[] walked = [Cs.Local(element, value, taken), .. rest];
            var loop = Cs.While(cursor.More(), Cs.Body(walked));
            List<CsStatement> inner = [Cs.Try(Cs.Body(loop), null, Cs.Body(cursor.Disposal()))];
            if (flagged)
            {
                inner.Add(StageForms.OutOfTheInnerLoop());
            }

            return (inner, []);
        });
        return value;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static string Position(int stage) => "position" + stage;
}

using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The rest of the body runs inside a loop over the inner sequence, through the enumerator System.Linq takes of it.
internal sealed class SelectManyForm : IStageForm
{
    private const string Enumerator = "global::System.Collections.Generic.IEnumerator";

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

        var cursor = "inner" + stage;
        var value = "value" + stage;
        var element = shape.Element(stage + 1);
        var link = shape.Plan.Stages[stage];
        var paired = link.Operator is OperatorKind.SelectManyResult or OperatorKind.SelectManyResultIndexed;
        var type = Cs.Generic(Enumerator, paired ? TypeText.Parse(link.TypeArguments[1]) : element);
        body.Add(Cs.Local(type, cursor, made.Member("GetEnumerator").Call()));
        var flagged = StageForms.FansOut(shape, shape.Stages);
        LoopScopes.Open(body, rest =>
        {
            var held = Cs.Id(cursor);
            CsExpression taken = held.Member("Current");
            if (paired)
            {
                taken = Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current), taken);
            }

            CsStatement[] walked = [Cs.Local(element, value, taken), .. rest];
            var loop = Cs.While(held.Member("MoveNext").Call(), Cs.Body(walked));
            var disposed = Cs.Body(Cs.Statement(held.Member("Dispose").Call()));
            List<CsStatement> inner = [Cs.Try(Cs.Body(loop), null, disposed)];
            if (flagged)
            {
                inner.Add(StageForms.OutOfTheInnerLoop());
            }

            return (inner, []);
        });
        return value;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static string Position(int stage) => "position" + stage;
}

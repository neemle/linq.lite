using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Take behind a join: the walk is left as soon as the last element it takes is through the rest of the body, so
// nothing more is read and no lambda runs for an element System.Linq never asks for (LINQ-552).
internal sealed class TakeForm : IStageForm
{
    public static readonly TakeForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        [Cs.Local(Cs.Type("int"), Taken(stage), Cs.Literal(0))];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var taken = Cs.Id(Taken(stage));
        var last = Cs.Binary(CsOperator.Equal, taken, Cs.Id(shape.Local(stage)));
        var full = Cs.Binary(CsOperator.OrElse, Cs.Id(StageForms.Left), last);
        body.Add(Cs.Statement(Arithmetic.Next(taken)));
        LoopScopes.Open(body, rest => (
            [
                Cs.DoWhile(Cs.Body([.. rest]), Cs.Literal(false)),
                Cs.If(full, Cs.Body([.. StageForms.LeaveWalk(shape, stage)])),
            ],
            []));
        return current;
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static string Taken(int stage) => "taken" + stage;
}

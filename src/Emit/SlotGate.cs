using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The mark of a slot: 0 quiet, +id took from an empty slot, -id returned with that record open, int.MinValue wide.
internal sealed record SlotGate(CsType Slot, string Suffix, CsExpression Wide, CsExpression Far)
{
    private const string Seen = "mark";
    private const string Id = "id";

    public CsExpression Empty => Cs.Binary(CsOperator.Equal, Free, Cs.Literal(null));

    public CsExpression Marked => Cs.Binary(CsOperator.NotEqual, Mark, Cs.Literal(0));

    public CsExpression Open => IsWide(Mark);

    public CsStatement[] Widened =>
    [
        Cs.If(NodeFactory.DynamicCode(), Cs.Body(Cs.Return(NodeFactory.RefValue(Wide)))),
        Cs.Return(NodeFactory.RefValue(Far.Call(NodeFactory.Ref(Free)))),
    ];

    private CsExpression Free => Cs.Id(SlotStripes.Free + Suffix);

    private CsExpression Mark => Cs.Id(SlotStripes.Mark + Suffix);

    private CsStatement Home => Cs.Return(NodeFactory.RefValue(Free));

    public CsStatement Call(string accessor) => Cs.Return(NodeFactory.RefValue(Cs.Id(accessor + Suffix).Call()));

    public CsStatement[] Unless(CsExpression test, params CsStatement[] otherwise) =>
        [Cs.If(test, Cs.Body(otherwise)), Home];

    public CsStatement[] Missed(CsExpression thread) =>
        [Cs.If(Open, Cs.Body(Widened)), Cs.Statement(Cs.Assign(Mark, thread)), Home];

    public CsStatement[] Returned(CsExpression thread)
    {
        var mark = Cs.Id(Seen);
        var id = Cs.Id(Id);
        var away = Cs.Binary(CsOperator.Equal, SlotStripes.Read(Free), Cs.Literal(null));
        var returned = Arithmetic.Negated(id);
        return
        [
            NodeFactory.Int(Seen, Mark),
            Cs.If(IsWide(mark), Cs.Body(Widened)),
            NodeFactory.Int(Id, thread),
            Marks(
                Cs.Binary(CsOperator.Equal, mark, id),
                NodeFactory.Conditional(away, returned, Cs.Literal(0))),
            Marks(Cs.Binary(CsOperator.Equal, mark, returned), Cs.Literal(0)),
            Marks(Cs.Binary(CsOperator.GreaterThan, mark, Cs.Literal(0)), returned),
            Marks(away, Cs.Literal(0)),
            Cs.Statement(Cs.Assign(Mark, Opened)),
            .. Widened,
        ];
    }

    private static CsExpression Opened => NodeFactory.TypeReference(Cs.Type("int")).Member("MinValue");

    private static CsExpression IsWide(CsExpression mark) => Cs.Binary(CsOperator.Equal, mark, Opened);

    private CsStatement Marks(CsExpression test, CsExpression value) =>
        Cs.If(test, Cs.Body(Cs.Statement(Cs.Assign(Mark, value)), Home));
}

using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class BufferedToList
{
    private const string Buffer = "buffer";
    private const string Count = "count";

    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var element = shape.Element(shape.TerminalIndex);
        var resultType = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var pool = ToListNames.SharedPool(element);
        yield return Cs.Var(Buffer, pool.Member("Rent").Call(Cs.Id("array").Member("Length")));
        yield return Cs.Var(Count, Cs.Literal(0));
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Buffer), Cs.Id(Count)), Cs.Id(last))));
        body.Add(Cs.Statement(Cs.PostIncrement(Cs.Id(Count))));
        yield return FusedLoop.Over(shape, body);
        yield return Cs.Local(resultType, shape.Accumulator, NodeFactory.New(resultType, Cs.Id(Count)));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, Cs.Id(Count)));
        var filled = NodeFactory.New(ToListNames.Span(element), Cs.Id(Buffer), Cs.Literal(0), Cs.Id(Count));
        yield return Cs.Statement(filled.Member("CopyTo").Call(ToListNames.Marshal("AsSpan").Call(list)));
        yield return Cs.Statement(pool.Member("Return").Call(Cs.Id(Buffer), ToListNames.HoldsReferences(element)));
        yield return Cs.Return(list);
    }
}

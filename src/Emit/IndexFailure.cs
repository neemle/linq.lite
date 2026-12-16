using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class IndexFailure
{
    private const string Exception = "ArgumentOutOfRangeException";

    private const string ParameterName = "index";

    public static bool Declares(ChainShape shape) =>
        shape.Plan.Terminal.Kind == TerminalKind.ElementAt && shape.Plan.Root == RootKind.Array;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression empty)
    {
        if (Declares(shape))
        {
            yield return Cs.If(empty, Cs.Body(Cs.Return(Delegated(shape))));
        }

        yield return Cs.Throw(NodeFactory.New(Cs.Type(Exception), Cs.Literal(ParameterName)));
    }

    private static CsExpression Delegated(ChainShape shape)
    {
        var element = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var none = NodeFactory.Generic("global::System.Array", "Empty", element).Call();
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        return NodeFactory.Generic("global::System.Linq.Enumerable", "ElementAt", element).Call(none, index);
    }
}

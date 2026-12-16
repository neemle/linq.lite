using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An empty array never takes a carrier: the first link answers the empty array of System.Linq, every later link
// passes it on and every terminal asks System.Linq about it (LINQ-235, Architecture Decision version 7, item 19).
internal static class EmptyArray
{
    private const string Source = "source";
    private const string Enumerable = "global::System.Linq.Enumerable";

    public static bool Applies(ChainShape shape) => shape.Plan.Root == RootKind.Array;

    public static CsExpression Result(ChainShape shape, int stage) => NodeFactory
        .Generic("global::System.Array", "Empty", TypeText.Parse(shape.SignatureText(stage + 1)))
        .Call();

    public static CsStatement Guard(ChainShape shape, int stage, CsExpression items) => Cs.If(
        Cs.Binary(CsOperator.Equal, items.Member("Length"), Cs.Literal(0)),
        Cs.Body(Cs.Return(Result(shape, stage))));

    // The statement of a later link whose input is not a carrier: only the empty array can be.
    public static CsStatement Passed(ChainShape shape, int stage, string argument, CsExpression carrier)
    {
        var result = shape.Plan.Stages[stage].Operator == OperatorKind.Where
            ? Cs.Id(Source)
            : Result(shape, stage);
        return Cs.If(
            Cs.Binary(CsOperator.Equal, carrier, Cs.Literal(null)),
            Cs.Body(
                Cs.If(
                    Cs.Binary(CsOperator.Equal, Cs.Id(argument), Cs.Literal(null)),
                    Cs.Body(ArgumentChecks.Throw(argument))),
                Cs.Return(result)));
    }

    // The statement of a terminal whose input is not a carrier: System.Linq answers over the empty array.
    public static CsStatement Terminal(ChainShape shape, CsExpression carrier)
    {
        var terminal = shape.Plan.Terminal;
        var arguments = new[] { Cs.Id(Source) }.Concat(terminal.Arguments.Select(argument => Cs.Id(argument.Name)));
        var call = NodeFactory.TypeReference(Cs.Type(Enumerable))
            .Member(TerminalForms.Method(terminal.Kind))
            .Call([.. arguments]);
        return Cs.If(Cs.Binary(CsOperator.Equal, carrier, Cs.Literal(null)), Cs.Body(Cs.Return(call)));
    }
}

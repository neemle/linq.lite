using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ArgumentChecks
{
    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name) =>
        Releasing(shape, chain, name, shape.RootLevel.PutSlot);

    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name, CsExpression slot) =>
        Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)),
            Cs.Body([.. CarrierRelease.Statements(shape, chain, slot), Throw(name)]));

    // Not ArgumentNullException.ThrowIfNull: its stack frames make the captured trace outgrow System.Linq's (LINQ-251).
    public static CsStatement Rejected(string name) =>
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body(Throw(name)));

    public static CsStatement Throw(string name) =>
        Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(name)));
}

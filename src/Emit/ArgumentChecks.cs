using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ArgumentChecks
{
    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name) =>
        Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)),
            Cs.Body([.. CarrierRelease.Statements(shape, chain), Throw(name)]));

    // Throws here: ArgumentNullException.ThrowIfNull adds frames System.Linq lacks to the stack trace (LINQ-251).
    public static CsStatement Rejected(string name) =>
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body(Throw(name)));

    public static CsStatement Throw(string name) =>
        Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(name)));
}

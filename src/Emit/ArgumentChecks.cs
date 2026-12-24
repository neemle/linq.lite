using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ArgumentChecks
{
    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name) =>
        Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)),
            Cs.Body([.. CarrierRelease.Statements(shape, chain), Throw(name)]));

    // Throws from the checking method itself: ArgumentNullException.ThrowIfNull adds frames that System.Linq does not
    // have, and the captured stack trace of an unoptimized call then outgrows its first buffer (LINQ-251).
    public static CsStatement Rejected(string name) =>
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body(Throw(name)));

    public static CsStatement Throw(string name) =>
        Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(name)));
}

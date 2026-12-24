using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ArgumentChecks
{
    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name) =>
        Releasing(name, CarrierRelease.Statements(shape, chain));

    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name, CsExpression slot) =>
        Releasing(name, CarrierRelease.Whole(shape, chain, slot));

    private static CsStatement Releasing(string name, IEnumerable<CsStatement> released) => Cs.If(
        Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)),
        Cs.Body([.. released, Throw(name)]));

    // Not ArgumentNullException.ThrowIfNull: its stack frames make the captured trace outgrow System.Linq's (LINQ-251).
    public static CsStatement Rejected(string name) =>
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body(Throw(name)));

    public static CsStatement Throw(string name) =>
        Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(name)));
}

using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ArgumentChecks
{
    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name) =>
        Rejected(name, [.. CarrierRelease.Statements(shape, chain)]);

    public static CsStatement Releasing(ChainShape shape, CsExpression chain, string name, CsExpression slot) =>
        Rejected(name, [.. CarrierRelease.Whole(shape, chain, slot)]);

    public static CsStatement Chained(ChainShape shape, CsExpression chain, string name, CsExpression slot) =>
        Rejected(name, [.. CarrierRelease.Statements(shape, chain, slot)]);

    // Not ArgumentNullException.ThrowIfNull: its stack frames make the captured trace outgrow System.Linq's (LINQ-251).
    public static CsStatement Rejected(string name, params CsStatement[] first) =>
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body([.. first, Throw(name)]));

    private static CsStatement Throw(string name) =>
        Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(name)));
}

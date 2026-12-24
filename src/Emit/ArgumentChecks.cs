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

    // Not ArgumentNullException.ThrowIfNull: its stack frames make the captured trace outgrow System.Linq's (LINQ-251).
    public static CsStatement Rejected(string name, params CsStatement[] first) =>
        Cs.If(Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)), Cs.Body([.. first, Throw(name)]));

    // Chunk refuses a size below one before it looks at the source's elements.
    public static CsStatement BelowOne(string name, params CsStatement[] first) => Cs.If(
        Cs.Binary(CsOperator.LessThan, Cs.Id(name), Cs.Literal(1)),
        Cs.Body([
            .. first,
            Cs.Throw(NodeFactory.New(Cs.Type("ArgumentOutOfRangeException"), Cs.Literal(name))),
        ]));

    private static CsStatement Throw(string name) =>
        Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(name)));
}

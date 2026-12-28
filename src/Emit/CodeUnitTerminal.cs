using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Min() and Max() of a string: the default comparer of char orders code units, so an index loop finds the same one.
internal static class CodeUnitTerminal
{
    private const string Position = "position";
    private const string Unit = "unit";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var found = Cs.Id(shape.Accumulator);
        var position = Cs.Id(Position);
        var unit = Cs.Id(Unit);
        var length = items.Member("Length");
        yield return Cs.If(Cs.Binary(CsOperator.Equal, length, Cs.Literal(0)), Cs.Body([.. exit.Missing]));
        yield return Cs.Local(shape.Element(0), shape.Accumulator, NodeFactory.Index(items, Cs.Literal(0)));
        var replaces = Cs.Binary(TerminalForms.Replacing(shape.Plan.Terminal.Kind), unit, found);
        CsStatement[] body =
        [
            Cs.Local(shape.Element(0), Unit, NodeFactory.Index(items, position)),
            Cs.If(replaces, Cs.Body(Cs.Statement(Cs.Assign(found, unit)))),
        ];
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        var more = Cs.Binary(CsOperator.LessThan, position, length);
        yield return Cs.For(NodeFactory.Counter(Position, Cs.Literal(1)), more, step, Cs.Body(body));
        yield return Cs.Return(found);
    }
}

using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SizedToArray
{
    private const string Length = "length";
    private const string At = "at";

    // Added values over a counted source: one array of the count System.Linq takes, filled in the order of the parts.
    public static IEnumerable<CsStatement> Walked(ChainShape shape, TerminalExit exit)
    {
        var array = Cs.Id(shape.Accumulator);
        var at = Cs.Id(At);
        var (_, whole) = WrappedTerminal.Cheap(shape);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(
            type, shape.Accumulator, NodeFactory.NewArray(shape.Element(shape.TerminalIndex), whole));
        yield return NodeFactory.Int(At, Cs.Literal(0));
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(Cs.Assign(NodeFactory.Index(array, at), Cs.Id(current))));
        body.Add(Cs.Statement(Arithmetic.Next(at)));
        foreach (var statement in FusedLoop.Over(shape, body).Concat(exit.Answer(array)))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var element = shape.Element(shape.TerminalIndex);
        var array = Cs.Id(shape.Accumulator);
        var length = Cs.Id(Length);
        yield return NodeFactory.Int(Length, Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember));
        if (!shape.RefusesEmptyArray && !shape.OverGenerated)
        {
            yield return Cs.If(
                Cs.Binary(CsOperator.Equal, length, Cs.Literal(0)),
                Cs.Body([.. exit.Answer(EmptyArray.Result(shape, shape.TerminalIndex - 1))]));
        }

        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(element, length));
        foreach (var statement in SizedFill.Statements(shape, array, exit.Answer(array)))
        {
            yield return statement;
        }
    }
}

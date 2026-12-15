using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal sealed record LastExit(
    Func<CsExpression, IEnumerable<CsStatement>> Answer,
    IReadOnlyList<CsStatement> Missing,
    IReadOnlyList<CsStatement> Second)
{
    public static LastExit Closed(ChainShape shape) => new(value => [Cs.Return(value)], MissingAnswer(shape), []);

    public static LastExit Only(ChainShape shape) => Closed(shape) with { Second = [Failures.Second(shape)] };

    public static LastExit Pushed(ChainShape shape) =>
        new(value => [Cs.Statement(HeadPush.Push(shape, value)), Cs.Return()], [], []);

    public static IReadOnlyList<CsStatement> MissingAnswer(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        if (TerminalForms.Result(kind) != ResultForm.Element)
        {
            return [Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default()))];
        }

        var emptied = Cs.Binary(CsOperator.Equal, Cs.Id(ChainShape.ItemsName).Member("Length"), Cs.Literal(0));
        return Failures.IsIndexed(kind) ? [.. IndexFailure.Statements(shape, emptied)] : [Failures.Missing(shape)];
    }
}

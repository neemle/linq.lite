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

    public static LastExit Only(ChainShape shape) => Closed(shape) with { Second = [MoreThanOne.Raise(shape)] };

    public static LastExit Pushed(ChainShape shape) =>
        new(value => [Cs.Statement(HeadPush.Push(shape, value)), Cs.Return()], [], []);

    public static IReadOnlyList<CsStatement> MissingAnswer(ChainShape shape) =>
        TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Element
            ? [NoElements.Raise(shape)]
            : [Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default()))];
}

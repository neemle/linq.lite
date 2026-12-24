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

    public static IReadOnlyList<CsStatement> MissingAnswer(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        if (TerminalForms.Result(kind) != ResultForm.Element)
        {
            return [Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default()))];
        }

        return [Failures.IsIndexed(kind) ? Failures.Outside() : Failures.Missing(shape)];
    }
}

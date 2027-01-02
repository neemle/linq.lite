using System;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A First walk behind an interface cannot be inlined: it hands a miss back and its interceptor throws (LINQ-678).
internal static class ThrownByTheCaller
{
    private const string Flag = "missing";

    private const string Found = "found";

    public static bool Applies(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.First or TerminalKind.FirstPredicate
        && shape is { ThroughInterface: true, Stepped: false, Compact: false };

    public static CsStatement[] Miss(ChainShape shape) =>
    [
        Cs.Statement(Cs.Assign(Cs.Id(Flag), Cs.Literal(true))),
        Nothing.Answered(shape.Plan.Terminal),
    ];

    public static MethodBuilder<TypeBuilder<FileBuilder>> Flagged(
        MethodBuilder<TypeBuilder<FileBuilder>> walk) => walk.Parameter(Cs.Type("bool"), Flag, "ref");

    public static CsStatement[] Called(ChainShape shape, Func<CsExpression, CsExpression> walk) =>
    [
        Cs.Local(Cs.Type("bool"), Flag, Cs.Literal(false)),
        Cs.Local(TypeText.Parse(shape.Signature.ResultType), Found, walk(NodeFactory.Ref(Cs.Id(Flag)))),
        Cs.If(Cs.Id(Flag), Cs.Body(Failures.Missing(shape))),
        Cs.Return(Cs.Id(Found)),
    ];
}

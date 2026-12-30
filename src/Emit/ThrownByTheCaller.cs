using System;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A First walk hands a miss back and its caller throws: one frame less between the throw and the catch (LINQ-678).
internal static class ThrownByTheCaller
{
    private const string Flag = "missing";

    private const string Found = "found";

    public static bool Applies(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.First or TerminalKind.FirstPredicate
        && shape is { OwnFrame: false, Compact: false };

    // A walk that its interceptors call: a site's own method that walks itself throws where it stands.
    public static bool Slotted(ChainShape shape) =>
        Applies(shape) && shape is { PerSite: false, ThroughInterface: false, Stepped: false };

    // A carrier's method that its interceptor calls through the interface.
    public static bool Carried(ChainShape shape) =>
        Applies(shape) && shape is { ThroughInterface: true, Stepped: false };

    public static CsStatement[] Miss =>
    [
        Cs.Statement(Cs.Assign(Cs.Id(Flag), Cs.Literal(true))),
        Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default())),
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

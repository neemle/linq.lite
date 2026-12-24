using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class InterfaceCall
{
    private const string JumpOption = "AggressiveOptimization";

    private const string Unsafe = "global::System.Runtime.CompilerServices.Unsafe";

    private const string Fused = "fused";

    // Compiled optimised from its first call, a method that ends in a call jumps there and leaves no frame.
    private static bool Jumps(ChainShape shape) =>
        shape.Plan.Optimized && TerminalForms.ThrowsFromItsLoop(shape.Plan.Terminal.Kind);

    private static bool RaisesInIt(ChainShape shape) => shape.Plan.Optimized
        && (TerminalForms.Raises(shape.Plan.Terminal.Kind) || Failures.IsIndexed(shape.Plan.Terminal.Kind));

    public static MethodBuilder<TypeBuilder<FileBuilder>> Forwarding(
        MethodBuilder<TypeBuilder<FileBuilder>> method,
        ChainShape shape) =>
        Jumps(shape) || RaisesInIt(shape) ? method.Attribute(SiteBuilder.Impl(JumpOption)) : method;

    public static CsAttribute Compiled(ChainShape shape) => Jumps(shape)
        ? SiteBuilder.Impl("AggressiveInlining", JumpOption)
        : SiteBuilder.Inlined();

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression source)
    {
        var type = TerminalInterface.Called(shape);
        if (shape.TakesReturned)
        {
            var carried = ForeignList.Carried(source, type, Fused, StandDown.Returned(shape));
            return [.. carried, .. Answered(shape, Cs.Id(Fused))];
        }

        if (!EmptyArray.Applies(shape))
        {
            return Answered(shape, NodeFactory.Cast(type, source));
        }

        var fused = Cs.Id(Fused);
        return
        [
            Cs.Local(Cs.Nullable(type), Fused, NodeFactory.As(type, source)),
            EmptyArray.Terminal(shape, fused),
            .. Answered(shape, fused),
        ];
    }

    private static IEnumerable<CsStatement> Answered(ChainShape shape, CsExpression carrier)
    {
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        return [Cs.Return(carrier.Member(TerminalInterface.Method(shape)).Call([.. arguments]))];
    }

    public static CsExpression Reinterpreted(string name, string from, string to)
    {
        var method = NodeFactory.TypeReference(Cs.Type(Unsafe)).Member("As");
        var typed = method with { TypeArguments = new Values<CsType>([TypeText.Parse(from), TypeText.Parse(to)]) };
        return typed.Call(NodeFactory.Ref(Cs.Id(name)));
    }
}

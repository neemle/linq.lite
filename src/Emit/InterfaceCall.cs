using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class InterfaceCall
{
    private const string JumpOption = "AggressiveOptimization";

    private const string Fused = "fused";

    private const string Result = "result";

    private const string Unsafe = "global::System.Runtime.CompilerServices.Unsafe";

    // Compiled optimised from its first call, a method that ends in a call jumps there and leaves no frame.
    private static bool Jumps(ChainShape shape) =>
        shape.Plan.Optimized && TerminalForms.OwnFrame(shape.Plan.Terminal.Kind);

    public static MethodBuilder<TypeBuilder<FileBuilder>> Forwarding(
        MethodBuilder<TypeBuilder<FileBuilder>> method,
        ChainShape shape) => Jumps(shape) ? method.Attribute(SiteBuilder.Impl(JumpOption)) : method;

    public static CsAttribute Compiled(ChainShape shape) => Jumps(shape) && shape.Declared is null
        ? SiteBuilder.Impl("AggressiveInlining", JumpOption)
        : SiteBuilder.Inlined();

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression source)
    {
        var type = TerminalInterface.Type(shape);
        if (shape.LeavesIndexedLists)
        {
            var carried = ForeignList.Carried(type, Fused, EmptyArray.Uncarried(shape));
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
        var arguments = shape.Plan.Terminal.Arguments.Zip(shape.Signature.Arguments, Passed);
        var call = carrier.Member(TerminalInterface.Method(shape)).Call([.. arguments]);
        if (shape.Declared is not { } declared)
        {
            return [Cs.Return(call)];
        }

        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        return [Cs.Local(result, Result, call), Cs.Return(Finished(shape, declared))];
    }

    private static CsExpression Finished(ChainShape shape, Terminal declared)
    {
        var computed = shape.Plan.Terminal.ResultType;
        if (!shape.DefersSelector)
        {
            return Reinterpreted(Result, computed, declared.ResultType);
        }

        var accumulator = Reinterpreted(Result, computed, declared.Arguments[0].TypeText);
        return Cs.Id(declared.Arguments[2].Name).Call(accumulator);
    }

    private static CsExpression Passed(TerminalArgument taken, TerminalArgument declared) =>
        taken.TypeText == declared.TypeText
            ? Cs.Id(declared.Name)
            : Reinterpreted(declared.Name, declared.TypeText, taken.TypeText);

    private static CsExpression Reinterpreted(string name, string from, string to)
    {
        var method = NodeFactory.TypeReference(Cs.Type(Unsafe)).Member("As");
        var typed = method with { TypeArguments = new Values<CsType>([TypeText.Parse(from), TypeText.Parse(to)]) };
        return typed.Call(NodeFactory.Ref(Cs.Id(name)));
    }
}

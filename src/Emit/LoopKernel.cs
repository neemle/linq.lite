using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Under JIT a list Count walks in a static kernel that receives the span, as System.Linq's kernels do.
internal static class LoopKernel
{
    private const string Suffix = "Loop";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (!Applies(shape))
        {
            return type;
        }

        var method = type.Method(TypeText.Parse(shape.Plan.Terminal.ResultType), Name(shape)).Private().Static()
            .Parameter(Cs.Generic("global::System.Span", shape.Element(0)), ChainShape.ItemsName);
        foreach (var (input, name) in Inputs(shape))
        {
            method = method.Parameter(input, name);
        }

        foreach (var parameter in shape.TerminalParameters)
        {
            method = method.Generic(parameter);
        }

        return method.Body([.. TerminalBuilder.Answer(shape, TerminalExit.Of(shape))]).End();
    }

    // The test is a constant under NativeAOT: the statements after it run there and the kernel is unreachable.
    public static IEnumerable<CsStatement> Taken(ChainShape shape)
    {
        if (!Applies(shape))
        {
            return [];
        }

        CsExpression[] passed = [Cs.Id(ChainShape.ItemsName), .. Inputs(shape).Select(input => Cs.Id(input.Name))];
        return [Cs.If(NodeFactory.DynamicCode(), Cs.Body(Cs.Return(Cs.Id(Name(shape)).Call(passed))))];
    }

    // A body that is its site's own frame keeps its loop: a kernel is one frame more between a lambda and the caller.
    private static bool Applies(ChainShape shape) =>
        shape is
        {
            PerSite: false,
            Compact: false,
            OwnFrame: false,
            Upstream: null,
            IteratesSpan: true,
            Plan.Root: RootKind.List,
            Emission: TerminalEmission.FusedCount,
        }
        && shape.Plan.Stages.All(stage => stage.Operator is OperatorKind.Where or OperatorKind.Select);

    private static IEnumerable<(CsType Type, string Name)> Inputs(ChainShape shape) => shape.LoadedStages
        .Select(stage => (shape.HeldType(stage), shape.Local(stage)))
        .Concat(shape.Plan.Terminal.Arguments.Select(argument => (TypeText.Parse(argument.TypeText), argument.Name)));

    private static string Name(ChainShape shape) => shape.TerminalMethod + Suffix;
}

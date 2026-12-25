using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A counting or deciding walk of an array or a list stands in a method of its own over a ReadOnlySpan, as System.Linq's
// does: in the frame the JIT calls the list's Span indexer for each element and counts an array at more instructions.
internal static class LoopKernel
{
    private const string Suffix = "Loop";

    private static readonly HashSet<TerminalKind> Taken =
    [
        TerminalKind.Count,
        TerminalKind.CountPredicate,
        TerminalKind.LongCount,
        TerminalKind.LongCountPredicate,
        TerminalKind.Any,
        TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate,
    ];

    public static IEnumerable<CsStatement> Around(ChainShape shape, IEnumerable<CsStatement> walked)
    {
        CsStatement[] body = [.. walked];
        return Applies(shape) && body.Any(Loops) ? Called(shape, body) : body;
    }

    // Only a walk by position over the items themselves: a list walked by its enumerator keeps its check of a change.
    private static bool Applies(ChainShape shape) =>
        shape.Plan is { Root: RootKind.Array or RootKind.List, Collection: null, Opening: null }
        && shape.Upstream is null
        && !shape.Compact
        && !shape.ReadsByIndex
        && (shape.Plan.Root == RootKind.Array || shape.IteratesSpan)
        && Taken.Contains(shape.Plan.Terminal.Kind)
        && shape.Plan.Stages.All(Plain)
        && !PointerElements.In(shape.Plan);

    private static bool Plain(Stage stage) => stage.Operator is OperatorKind.Where or OperatorKind.Select
        && stage.ArgumentKind == ArgumentKind.Delegate
        && stage.Rest.Length == 0;

    private static bool Loops(CsNode node) =>
        node is CsStatement { Kind: StatementKind.For or StatementKind.While or StatementKind.ForEach }
        || node.Children.Any(Loops);

    private static CsStatement[] Called(ChainShape shape, CsStatement[] body)
    {
        var name = shape.TerminalMethod + Suffix;
        (CsType Type, string Name)[] taken =
        [
            (Cs.Generic("global::System.ReadOnlySpan", shape.Element(0)), ChainShape.ItemsName),
            .. Enumerable.Range(0, shape.Stages).Select(stage => (shape.HeldType(stage), shape.Local(stage))),
            .. shape.Signature.Arguments.Select(argument => (TypeText.Parse(argument.TypeText), argument.Name)),
        ];
        var function = new CsStatement(StatementKind.LocalFunction, null!, string.Empty)
        {
            Function = new CsMethod(TypeText.Parse(shape.Signature.ResultType), name)
            {
                Modifiers = new Values<string>(["static"]),
                Attributes = new Values<CsAttribute>([SiteBuilder.Impl("NoInlining")]),
                Parameters = new Values<CsParameter>(
                    [.. taken.Select(parameter => new CsParameter(parameter.Type, parameter.Name))]),
                Body = Cs.Body(body),
            },
        };
        CsExpression[] passed = [.. taken.Select(parameter => Cs.Id(parameter.Name))];
        return [Cs.Return(Cs.Id(name).Call(passed)), function];
    }
}

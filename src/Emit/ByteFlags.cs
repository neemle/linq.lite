using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Distinct over an 8-bit quiet element: a flag a value instead of a set, and the values kept on the stack.
internal static class ByteFlags
{
    private const string Unsafe = "global::System.Runtime.CompilerServices.Unsafe";

    private const int Values = 256;

    private const string Kept = "kept";

    private const string Filled = "filled";

    public static bool Applies(ChainShape shape, int stage) => shape.Plan.Stages[stage] is
    { Operator: OperatorKind.Distinct, Quiet: true, Width: QuietWidth.Bits8 };

    public static IEnumerable<CsStatement> Locals(int stage) =>
    [
        Stacked(Cs.Type("bool"), DistinctForm.Name(stage)),
        Cs.Statement(Cs.Id(DistinctForm.Name(stage)).Member("Clear").Call()),
    ];

    public static void Step(ChainShape shape, int stage, string current, List<CsStatement> body)
    {
        var element = TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[0]);
        var value = "seenValue" + stage;
        var code = "seenCode" + stage;
        var read = NodeFactory.TypeReference(Cs.Type(Unsafe)).Member("As") with
        { TypeArguments = new Values<CsType>([element, Cs.Type("byte")]) };
        var flag = NodeFactory.Index(Cs.Id(DistinctForm.Name(stage)), Cs.Id(code));
        body.Add(Cs.Local(element, value, Cs.Id(current)));
        body.Add(Cs.Local(Cs.Type("byte"), code, read.Call(NodeFactory.Ref(Cs.Id(value)))));
        body.Add(Cs.If(flag, Cs.Body(Cs.Continue())));
        body.Add(Cs.Statement(Cs.Assign(flag, Cs.Literal(true))));
    }

    public static IEnumerable<CsStatement> Gathered(
        ChainShape shape,
        TerminalExit exit,
        System.Func<System.Func<string, IEnumerable<CsStatement>>, IEnumerable<CsStatement>> walked)
    {
        var element = shape.ReadElement;
        var kept = Cs.Id(Kept);
        var filled = Cs.Id(Filled);
        IEnumerable<CsStatement> Stored(string current) =>
        [
            Cs.Statement(Cs.Assign(NodeFactory.Index(kept, filled), Cs.Id(current))),
            Cs.Statement(Arithmetic.Next(filled)),
        ];
        var first = kept.Member("Slice").Call(Cs.Literal(0), filled);
        return
        [
            Stacked(element, Kept),
            NodeFactory.Int(Filled, Cs.Literal(0)),
            .. walked(Stored),
            .. shape.Plan.Terminal.Kind == TerminalKind.ToList
                ? Listed(shape, exit, first)
                : exit.Answer(first.Member("ToArray").Call()),
        ];
    }

    private static IEnumerable<CsStatement> Listed(ChainShape shape, TerminalExit exit, CsExpression first)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var filled = Cs.Id(Filled);
        return
        [
            Cs.Local(type, shape.Accumulator, NodeFactory.New(type, filled)),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, filled)),
            Cs.Statement(first.Member("CopyTo").Call(ToListNames.Marshal("AsSpan").Call(list))),
            .. exit.Answer(list),
        ];
    }

    private static CsStatement Stacked(CsType element, string name) => Cs.Local(
        Cs.Generic("global::System.Span", element),
        name,
        NodeFactory.Stacked(element, Cs.Literal(Values)));
}

using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An 8-bit quiet key of Distinct, Union, Except, Intersect and the By forms: a flag a value instead of a set.
internal static class ByteFlags
{
    private const string Unsafe = "global::System.Runtime.CompilerServices.Unsafe";

    private const int Values = 256;

    private const string Kept = "kept";

    private const string Filled = "filled";

    private static readonly HashSet<OperatorKind> Tested =
    [
        OperatorKind.Distinct, OperatorKind.DistinctBy, OperatorKind.Union, OperatorKind.UnionBy,
        OperatorKind.Except, OperatorKind.ExceptBy, OperatorKind.Intersect, OperatorKind.IntersectBy,
    ];

    public static bool SetTests(OperatorKind link) => Tested.Contains(link);

    public static bool Applies(ChainShape shape, int stage) => shape.Plan.Stages[stage] is
    { Quiet: true, Width: QuietWidth.Bits8 } link && SetTests(link.Operator);

    public static IEnumerable<CsStatement> Locals(int stage) =>
    [
        Stacked(Cs.Type("bool"), DistinctForm.Name(stage)),
        Cs.Statement(Cs.Id(DistinctForm.Name(stage)).Member("Clear").Call()),
    ];

    public static void Step(ChainShape shape, int stage, CsExpression key, List<CsStatement> body)
    {
        var (flag, read) = Read(shape, stage, key);
        body.AddRange(read);
        body.Add(Cs.If(flag, Cs.Body(Cs.Continue())));
        body.Add(Cs.Statement(Cs.Assign(flag, Cs.Literal(true))));
    }

    // Intersect yields a value of the second sequence once: its flag is set by the fill and taken by the walk.
    public static void Take(ChainShape shape, int stage, CsExpression key, List<CsStatement> body)
    {
        var (flag, read) = Read(shape, stage, key);
        body.AddRange(read);
        body.Add(Cs.If(Cs.Unary(CsOperator.Not, flag), Cs.Body(Cs.Continue())));
        body.Add(Cs.Statement(Cs.Assign(flag, Cs.Literal(false))));
    }

    public static CsExpression Code(CsType element, CsExpression variable)
    {
        var read = NodeFactory.TypeReference(Cs.Type(Unsafe)).Member("As") with
        { TypeArguments = new Values<CsType>([element, Cs.Type("byte")]) };
        return read.Call(NodeFactory.Ref(variable));
    }

    private static (CsExpression Flag, CsStatement[] Read) Read(ChainShape shape, int stage, CsExpression key)
    {
        var element = TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[^1]);
        var value = "seenValue" + stage;
        var code = "seenCode" + stage;
        CsStatement[] read =
        [
            Cs.Local(element, value, key),
            Cs.Local(Cs.Type("byte"), code, Code(element, Cs.Id(value))),
        ];
        return (NodeFactory.Index(Cs.Id(DistinctForm.Name(stage)), Cs.Id(code)), read);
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

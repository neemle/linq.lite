using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Union and UnionBy: after the source the second sequence runs the same set test and the same rest of the body.
internal sealed class UnionForm : IStageForm
{
    private const string Set = "global::System.Collections.Generic.HashSet";

    private const int FirstCapacity = 7;

    private static readonly HashSet<TerminalKind> Collecting =
        [TerminalKind.Count, TerminalKind.ToArray, TerminalKind.ToList];

    public static readonly UnionForm Instance = new();

    public StageKind Kind => StageKind.MultiSource;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        if (ByteFlags.Applies(shape, stage))
        {
            return ByteFlags.Locals(stage);
        }

        var set = Held(shape, stage);
        if (DistinctKept.Keeps(shape, stage))
        {
            CsExpression[] sized = Keyed(shape, stage) ? [Cs.Literal(FirstCapacity)] : [];
            return DistinctKept.Locals(shape, stage, set, sized);
        }

        if (Keyed(shape, stage))
        {
            var made = NodeFactory.New(set, Cs.Literal(FirstCapacity), Comparer(shape, stage));
            return [Cs.Local(set, Name(stage), made)];
        }

        if (!Collecting.Contains(shape.Plan.Terminal.Kind))
        {
            return [Cs.Local(Cs.Nullable(set), Name(stage), Cs.Literal(null))];
        }

        CsExpression[] given = shape.Plan.Stages[stage].Rest.Length == 0 ? [] : [Comparer(shape, stage)];
        return [Cs.Local(set, Name(stage), NodeFactory.New(set, given))];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var tested = Tested(shape, stage, current);
        LoopScopes.Open(body, rest =>
        {
            CsStatement[] walked = [.. tested, .. rest];
            return ([.. walked], [Second(shape, stage, current, Cs.Body(walked))]);
        });
        return current;
    }

    private static CsStatement Second(ChainShape shape, int stage, string current, CsBody body)
    {
        var element = shape.Element(stage + 1);
        var operand = Cs.Id(shape.Local(stage));
        CsStatement Over(CsExpression source) => TypeSpelling.ForEach(element, current, source, body);
        var quiet = ByteFlags.Applies(shape, stage) || DistinctKept.Keeps(shape, stage);
        if (!quiet || !DistinctKept.Figure(shape) || shape.IsGeneratedOperand(stage)
            || Patterned(shape.Plan.Stages[stage].TypeArguments[0]) is not { } spelled)
        {
            return Over(operand);
        }

        var held = TypeText.Parse(spelled);
        var array = "secondArray" + stage;
        var listed = "secondList" + stage;
        var list = Cs.Generic("global::System.Collections.Generic.List", held);
        var exact = Cs.Binary(
            CsOperator.AndAlso,
            NodeFactory.Is(operand, Cs.DeclarationPattern(list, listed)),
            Cs.Binary(CsOperator.Equal, Cs.Id(listed).Member("GetType").Call(), NodeFactory.TypeOf(list)));
        var otherwise = Cs.If(exact, Cs.Body(Over(Cs.Id(listed))), Cs.Block([Over(operand)]));
        var given = NodeFactory.Is(operand, Cs.DeclarationPattern(TypeSpelling.ArrayOf(held), array));
        return Cs.Block([Cs.If(given, Cs.Body(Over(Cs.Id(array))), otherwise)]);
    }

    private static string? Patterned(string element) =>
        element.StartsWith("(", StringComparison.Ordinal) ? null
        : !element.EndsWith("?", StringComparison.Ordinal) || ValueTypes.Known(element) == true ? element
        : ValueTypes.Known(element) == false ? element.Substring(0, element.Length - 1) : null;

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) =>
        DistinctKept.Keeps(shape, stage) ? [DistinctKept.Use(shape, stage)] : [];

    private static List<CsStatement> Tested(ChainShape shape, int stage, string current)
    {
        List<CsStatement> tested = [];
        CsExpression key = Keyed(shape, stage)
            ? Cs.Id(shape.RestLocal(stage, 0)).Call(Cs.Id(current))
            : Cs.Id(current);
        if (ByteFlags.Applies(shape, stage))
        {
            ByteFlags.Step(shape, stage, key, tested);
            return tested;
        }

        var kept = DistinctKept.Keeps(shape, stage);
        if (kept && !Keyed(shape, stage) && shape.Plan.Terminal.Kind != TerminalKind.Count)
        {
            tested.Add(DistinctKept.SizedAtTheFirst(stage, FirstCapacity));
        }

        var set = Cs.Id(kept ? DistinctForm.Name(stage) : Name(stage));
        CsExpression added = set;
        if (!kept && !Keyed(shape, stage) && !Collecting.Contains(shape.Plan.Terminal.Kind))
        {
            var made = NodeFactory.New(Held(shape, stage), Cs.Literal(FirstCapacity), Comparer(shape, stage));
            var first = Cs.Binary(CsOperator.Equal, set, Cs.Literal(null));
            tested.Add(Cs.If(first, Cs.Body(Cs.Statement(Cs.Assign(set, made)))));
            added = NodeFactory.NullForgiving(set);
        }

        var repeated = Cs.Unary(CsOperator.Not, added.Member("Add").Call(key));
        tested.Add(Cs.If(repeated, Cs.Body(Cs.Continue())));
        return tested;
    }

    private static bool Keyed(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].Operator == OperatorKind.UnionBy;

    private static CsExpression Comparer(ChainShape shape, int stage)
    {
        var at = shape.Plan.Stages[stage].Rest.ToList().FindIndex(argument => argument.Kind == ArgumentKind.Comparer);
        return at < 0 ? Cs.Literal(null) : Cs.Id(shape.RestLocal(stage, at));
    }

    private static CsType Held(ChainShape shape, int stage) =>
        Cs.Generic(Set, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments.Last()));

    public static string Name(int stage) => "united" + stage;
}

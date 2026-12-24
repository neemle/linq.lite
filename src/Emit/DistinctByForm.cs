using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// DistinctBy: the set DistinctByIterator makes at the first element, before the first key is asked for.
internal sealed class DistinctByForm : IStageForm
{
    private const string Set = "global::System.Collections.Generic.HashSet";

    private const int FirstCapacity = 7;

    public static readonly DistinctByForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        [Cs.Local(Cs.Nullable(Held(shape, stage)), Name(stage), Cs.Literal(null))];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var set = Cs.Id(Name(stage));
        var rest = shape.Plan.Stages[stage].Rest.ToList();
        var comparer = rest.Count == 0 ? Cs.Literal(null) : (CsExpression)Cs.Id(shape.RestLocal(stage, 0));
        var made = NodeFactory.New(Held(shape, stage), Cs.Literal(FirstCapacity), comparer);
        var first = Cs.Binary(CsOperator.Equal, set, Cs.Literal(null));
        body.Add(Cs.If(first, Cs.Body(Cs.Statement(Cs.Assign(set, made)))));
        var add = NodeFactory.NullForgiving(set).Member("Add").Call(Cs.Id(shape.Local(stage)).Call(Cs.Id(current)));
        body.Add(Cs.If(Cs.Unary(CsOperator.Not, add), Cs.Body(Cs.Continue())));
        return current;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static CsType Held(ChainShape shape, int stage) =>
        Cs.Generic(Set, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments.Last()));

    private static string Name(int stage) => "keys" + stage;
}

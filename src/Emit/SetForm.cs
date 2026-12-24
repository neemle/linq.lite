using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Except, Intersect and their By forms: the set of the second sequence, made before the first element is read.
internal sealed class SetForm(bool removing) : IStageForm
{
    private const string Set = "global::System.Collections.Generic.HashSet";

    public static readonly SetForm Excepting = new(false);

    public static readonly SetForm Intersecting = new(true);

    public StageKind Kind => StageKind.SecondCursor;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        var key = shape.Plan.Stages[stage].TypeArguments.Last();
        var set = Cs.Generic(Set, TypeText.Parse(key));
        var made = NodeFactory.New(set, Cs.Id(shape.Local(stage)), Given(shape, stage, ArgumentKind.Comparer));
        return [Cs.Local(set, Name(stage), made)];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var selected = shape.Plan.Stages[stage].Rest.Any(argument => argument.Kind == ArgumentKind.Delegate);
        var key = selected
            ? Given(shape, stage, ArgumentKind.Delegate).Call(Cs.Id(current))
            : (CsExpression)Cs.Id(current);
        var found = Cs.Id(Name(stage)).Member(removing ? "Remove" : "Add").Call(key);
        body.Add(Cs.If(Cs.Unary(CsOperator.Not, found), Cs.Body(Cs.Continue())));
        return current;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    // The argument of that kind behind the second sequence; a comparer nobody gave is null.
    private static CsExpression Given(ChainShape shape, int stage, ArgumentKind kind)
    {
        var rest = shape.Plan.Stages[stage].Rest.ToList();
        var at = rest.FindIndex(argument => argument.Kind == kind);
        return at < 0 ? Cs.Literal(null) : Cs.Id(shape.RestLocal(stage, at));
    }

    private static string Name(int stage) => "set" + stage;
}

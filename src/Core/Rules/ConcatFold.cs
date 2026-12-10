using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal sealed class ConcatFold
{
    private readonly AnswerContext c;
    private readonly bool packed;
    private readonly ImmutableArray<ConcatOperand> operands;
    private readonly List<LocalVar> views = [];
    private LocalVar? current;
    private LocalVar? count;
    private LocalVar? empty;
    private LocalVar? live;

    internal ConcatFold(AnswerContext c)
    {
        this.c = c;
        packed = PackedRun.Applies(c.Plan);
        var seconds = c.Plan.Operators.OfType<ConcatOp>()
            .Select(o => new ConcatOperand(c.OperatorValue(o.Second), o.Class));
        operands = [new ConcatOperand(c.SourceRef, c.Plan.Source), .. seconds];
    }

    internal TypeRef Item => AnswerContext.T(c.Plan.Source.Element);

    internal Stmt Missing(bool orDefault, ThrowKind kind, string? parameter) =>
        orDefault ? Terms.Give(new DefaultOf(Item)) : new Throw(kind, parameter);

    internal TypeRef View => new($"global::System.Collections.Generic.IList<{c.Plan.Source.Element.Display}>");

    internal bool Folds => operands.Any(o => o.IsArray);

    internal LocalVar Current => current!;

    internal LocalVar Parts => live!;

    internal Expr N => Folds ? Terms.Ref(count!) : Terms.Num(operands.Length);

    internal bool IsPair => !Folds && operands.Length == 2;

    internal Expr Part(Expr index) => Terms.Slot(Terms.Ref(live!), index);

    internal ImmutableArray<Stmt> Before()
    {
        List<Stmt> body = [];
        foreach (var operand in operands)
        {
            var view = c.Builder.NewLocal("operand", View);
            views.Add(view);
            body.Add(c.Builder.DeclareLocal(view, operand.Reference));
        }
        if (Folds) body.AddRange(Pick());
        return [.. body];
    }

    private Expr Empty(int index) => !operands[index].IsArray ? new BoolConst(false)
        : packed ? Terms.Same(Terms.Length(Terms.Ref(views[index])), Terms.Num(0))
        : Terms.Same(new ReadCount(operands[index].Reference, SourceKind.Array), Terms.Num(0));

    private IEnumerable<Stmt> Pick()
    {
        current = c.Builder.NewLocal("current", View);
        count = c.Builder.NewLocal("count", Terms.Int);
        empty = c.Builder.NewLocal("empty", Terms.Bool);
        yield return c.Builder.DeclareLocal(current, Terms.Ref(views[0]));
        yield return c.Builder.DeclareLocal(count, Terms.Num(1));
        yield return c.Builder.DeclareLocal(empty, Empty(0));
        for (var i = 1; i < operands.Length; i++) yield return PickStep(i);
    }

    private Stmt PickStep(int index)
    {
        var restart = Terms.Block(Terms.Set(current!, Terms.Ref(views[index])), Terms.Set(empty!, Empty(index)));
        var keep = operands[index].IsArray
            ? Terms.Block(Terms.When(Terms.Not(Empty(index)), Terms.Bump(count!, 1)))
            : Terms.Block(Terms.Bump(count!, 1));
        return new If(Terms.Ref(empty!), restart, keep);
    }

    internal ImmutableArray<Stmt> Allocate()
    {
        live = c.Builder.NewLocal("parts", new TypeRef(View.Display + "[]"));
        List<Stmt> body = [c.Builder.DeclareLocal(live, new NewArray(View, N))];
        if (Folds) body.AddRange(Fill());
        else body.AddRange(views.Select((view, i) => Store(Terms.Num(i), view)));
        return [.. body];
    }

    private IEnumerable<Stmt> Fill()
    {
        var filled = c.Builder.NewLocal("filled", Terms.Int);
        yield return c.Builder.DeclareLocal(filled, Terms.Num(1));
        yield return Store(Terms.Num(0), views[0]);
        yield return Terms.Set(empty!, Empty(0));
        for (var i = 1; i < operands.Length; i++) yield return FillStep(i, filled);
    }

    private Stmt Store(Expr index, LocalVar view) =>
        new WriteAt(Terms.Ref(live!), index, Terms.Ref(view), SourceKind.Array);

    private Stmt FillStep(int index, LocalVar filled)
    {
        var restart = Terms.Block(Store(Terms.Num(0), views[index]), Terms.Set(empty!, Empty(index)));
        var append = new List<Stmt> { Store(Terms.Ref(filled), views[index]), Terms.Bump(filled, 1) };
        ImmutableArray<Stmt> keep = operands[index].IsArray
            ? Terms.Block(Terms.When(Terms.Not(Empty(index)), [.. append]))
            : [.. append];
        return new If(Terms.Ref(empty!), restart, keep);
    }
}

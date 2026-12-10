using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class ConcatLead
{
    private sealed record Parts(AnswerContext C, AnswerContext Lead, IterNode Top, LocalVar View, TypeRef Item);

    internal static bool Applies(QueryPlan plan) =>
        plan.Operators.Length > 1 && plan.Operators[^1] is ConcatOp
        && plan.Operators.Take(plan.Operators.Length - 1).All(o => o is WhereOp or SelectOp);

    internal static void Check(QueryPlan plan)
    {
        if (plan.Source is not (ArraySource or ListSource or UserSealedIListSource or UserSealedCollectionSource))
            throw new RuleStop(null, "the lead of a Concat has a rule over an array, a List or a sealed collection");
        if (Second(plan).Class is not (ArraySource or ListSource))
            throw new RuleStop(null, "the lead of a Concat has a rule for an array or a List second");
        if (!Registered(plan.Terminal))
            throw new RuleStop(null, "the terminal after a lead and a Concat has no rule yet");
    }

    private static bool Registered(Terminal terminal) => terminal switch
    {
        CountT t => t.Predicate == null && !t.Long,
        AnyT t => t.Predicate == null,
        FirstT t => t.Predicate == null,
        LastT t => t.Predicate == null,
        ElementAtT or ContainsT or ToArrayT or ToListT => true,
        _ => false,
    };

    private static ConcatOp Second(QueryPlan plan) => (ConcatOp)plan.Operators[^1];

    private static QueryPlan Leading(QueryPlan plan) =>
        plan with { Operators = plan.Operators.RemoveAt(plan.Operators.Length - 1) };

    internal static Resolved Chain(QueryPlan plan)
    {
        var lead = Resolver.Resolve(Leading(plan));
        return new Resolved(plan.Source, null, [.. lead.Chain, "Concat2Iterator"]);
    }

    internal static (Folded Folded, string Rung) Compile(AnswerContext c)
    {
        var concat = Second(c.Plan);
        var item = AnswerContext.T(concat.Second.Type);
        var lead = c.Over(Leading(c.Plan));
        var resolved = Resolver.Resolve(lead.Plan);
        var list = new TypeRef($"global::System.Collections.Generic.IList<{item.Display}>");
        var view = c.Builder.NewLocal("second", list);
        var operand = c.OperatorValue(concat.Second);
        List<Stmt> body = [c.Builder.DeclareLocal(view, operand)];
        if (c.Plan.Source is ArraySource)
            body.Add(new If(Terms.Same(new ReadCount(c.SourceRef, SourceKind.Array), Terms.Num(0)),
                ConcatPlain.Answer(c, new ConcatPlain.Alone(item), Terms.Ref(view)), []));
        if (concat.Class is ArraySource)
            body.Add(Terms.When(Empty(operand), [.. Ladders.Compile(lead, resolved).Folded.Body]));
        body.AddRange(Composed(new Parts(c, lead, resolved.Top!, view, item)));
        return (new Folded([.. body], ConcatCompiler.Returns(c, item)), ConcatCompiler.Rung(c));
    }

    private static Expr Empty(Expr array) => Terms.Same(new ReadCount(array, SourceKind.Array), Terms.Num(0));

    private static ImmutableArray<Stmt> Composed(Parts p) => p.C.Plan.Terminal switch
    {
        CountT => Count(p),
        AnyT => Any(p),
        FirstT t => First(p, t.OrDefault),
        LastT t => Last(p, t.OrDefault),
        ElementAtT t => ElementAt(p, t.OrDefault),
        ToArrayT => ToArray(p),
        ToListT => ToList(p),
        _ => Contains(p),
    };

    private static Stmt Missing(Parts p, bool orDefault, ThrowKind kind, string? parameter) =>
        orDefault ? Terms.Give(new DefaultOf(p.Item)) : new Throw(kind, parameter);

    private static Expr Length(Parts p) => Terms.Length(Terms.Ref(p.View));

    private static ImmutableArray<Stmt> Count(Parts p)
    {
        if (p.Top.IsIndexedSelect)
            return Terms.Block(Terms.Give(Terms.Sum(IndexedAnswers.CountOf(p.Lead, p.Top), Length(p))));
        return Rewriting.Returns(Ladders.Count(p.Lead, p.Top).Item1.Body, count => Terms.Sum(count, Length(p)));
    }

    private static ImmutableArray<Stmt> Any(Parts p)
    {
        if (p.Top.IsIndexedSelect) return Counted(p);
        var second = Terms.Differs(Length(p), Terms.Num(0));
        return Rewriting.Returns(Ladders.Any(p.Lead, p.Top).Item1.Body, any => OrElse(any, second));
    }

    private static ImmutableArray<Stmt> Counted(Parts p)
    {
        var total = p.C.Builder.NewLocal("total", Terms.Int);
        var first = p.C.Builder.NewLocal("first", AnswerContext.T(p.Top.Output));
        var lead = IndexedAnswers.CountOf(p.Lead, p.Top);
        var cheap = Terms.When(Terms.AtLeast(Terms.Ref(total), Terms.Num(0)),
            Terms.Give(Terms.Differs(Terms.Ref(total), Terms.Num(0))));
        var started = Terms.When(Terms.Differs(lead, Terms.Num(0)),
            p.C.Builder.DeclareLocal(first, IndexedAnswers.FirstOf(p.Lead, p.Top)), Terms.Give(new BoolConst(true)));
        Expr empty = p.Top.IsArray ? new BoolConst(true) : Terms.Over(Length(p), Terms.Num(0));
        return Terms.Block(p.C.Builder.DeclareLocal(total, Terms.Sum(lead, Length(p))), cheap, started,
            Terms.Give(empty));
    }

    private static Expr OrElse(Expr any, Expr second) => any is BoolConst { Value: true } ? any : second;

    private static ImmutableArray<Stmt> First(Parts p, bool orDefault)
    {
        var first = Terms.Give(Terms.At(Terms.Ref(p.View), Terms.Num(0)));
        var head = Terms.When(Terms.Over(Length(p), Terms.Num(0)), first);
        var rest = Terms.Block(head, Missing(p, orDefault, ThrowKind.NoElements, null));
        var lead = Ladders.First(p.Lead, p.Top, false).Item1.Body;
        return Rewriting.Throws(lead, ThrowKind.NoElements, rest);
    }

    private static ImmutableArray<Stmt> Last(Parts p, bool orDefault)
    {
        var length = p.C.Builder.NewLocal("length", Terms.Int);
        var last = Terms.At(Terms.Ref(p.View), Terms.Minus(Terms.Ref(length), Terms.Num(1)));
        var head = Terms.Block(p.C.Builder.DeclareLocal(length, Length(p)),
            Terms.When(Terms.Over(Terms.Ref(length), Terms.Num(0)), Terms.Give(last)));
        var rest = Terms.Block(Missing(p, orDefault, ThrowKind.NoElements, null));
        var lead = Ladders.Last(p.Lead, p.Top, false).Item1.Body;
        return head.AddRange(Rewriting.Throws(lead, ThrowKind.NoElements, rest));
    }

    private static ImmutableArray<Stmt> ElementAt(Parts p, bool orDefault)
    {
        var at = p.C.Builder.NewLocal("at", Terms.Int);
        var read = Terms.Give(Terms.At(Terms.Ref(p.View), Terms.Ref(at)));
        var second = Terms.When(Terms.Below(Terms.Ref(at), Length(p)), read);
        var missing = Missing(p, orDefault, ThrowKind.ArgumentOutOfRange, "index");
        var declare = p.C.Builder.DeclareLocal(at, p.C.ValueRef);
        var refuse = Terms.When(Terms.Less(Terms.Ref(at), Terms.Num(0)), missing);
        var (lead, rest) = p.Top.IsIndexedSelect ? Indexed(p, at) : Walked(p, at);
        return Rewriting.Throws(lead, ThrowKind.ArgumentOutOfRange, rest.Add(second).Add(missing))
            .Insert(0, refuse).Insert(0, declare);
    }

    private static (ImmutableArray<Stmt> Lead, ImmutableArray<Stmt> Tail) Walked(Parts p, LocalVar at)
    {
        var consumer = new ConsumeElementAt(Terms.Ref(at), false, Counter: at);
        return (Streams.Fold(p.Lead, p.Top, ListAccess.Enumerator, consumer).Body, []);
    }

    private static (ImmutableArray<Stmt> Lead, ImmutableArray<Stmt> Tail) Indexed(Parts p, LocalVar at)
    {
        p.Lead.ValueOverride = Terms.Ref(at);
        var skip = Terms.Set(at, Terms.Minus(Terms.Ref(at), IndexedAnswers.CountOf(p.Lead, p.Top)));
        var lead = Ladders.ElementAt(p.Lead, p.Top, false).Item1.Body;
        return (lead, [skip]);
    }

    private static ImmutableArray<Stmt> Contains(Parts p)
    {
        var second = new CollectionContains(Terms.Ref(p.View), p.C.ValueRef);
        var lead = Ladders.Contains(p.Lead, p.Top).Item1.Body;
        return Rewriting.Returns(lead, found => found is BoolConst { Value: false } ? second : found);
    }

    private static ImmutableArray<Stmt> ToArray(Parts p)
    {
        var b = p.C.Builder;
        var secondCount = b.NewLocal("secondCount", Terms.Int);
        var fold = Streams.Fold(p.Lead, p.Top, ListAccess.Enumerator, new ConsumeToArray(Terms.Ref(secondCount)));
        var result = b.NewLocal("result", new TypeRef(p.Item.Display + "[]"));
        var at = Terms.Minus(new ReadCount(Terms.Ref(result), SourceKind.Array), Terms.Ref(secondCount));
        var body = Rewriting.Gives(fold.Body, value => Terms.Block(b.DeclareLocal(result, value),
            new CopyToArray(Terms.Ref(p.View), Terms.Ref(result), at), Terms.Give(Terms.Ref(result))));
        return body.Insert(0, b.DeclareLocal(secondCount, Length(p)));
    }

    private static ImmutableArray<Stmt> ToList(Parts p)
    {
        var b = p.C.Builder;
        var list = b.NewLocal("list", new TypeRef(RuntimeNames.ListOf(p.Item.Display)));
        var (sized, create) = Created(p);
        var walk = Streams.Fold(p.Lead, p.Top, ListAccess.Enumerator, new ConsumeAddTo(list)).Body;
        var add = new ListAddRange(list, Terms.Ref(p.View), p.Item);
        return Terms.Block([.. sized, b.DeclareLocal(list, create), .. walk, add, Terms.Give(Terms.Ref(list))]);
    }

    private static (ImmutableArray<Stmt> Sized, Expr Create) Created(Parts p)
    {
        var plain = new NewList(p.Item, null);
        if (!p.Top.IsIndexedSelect) return ([], plain);
        var total = p.C.Builder.NewLocal("total", Terms.Int);
        var counted = p.C.Builder.DeclareLocal(total, Terms.Sum(IndexedAnswers.CountOf(p.Lead, p.Top), Length(p)));
        return ([counted], new Conditional(Terms.Same(Terms.Ref(total), Terms.Num(-1)), plain,
            new NewList(p.Item, Terms.Ref(total))));
    }
}

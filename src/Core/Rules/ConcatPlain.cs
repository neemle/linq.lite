using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class ConcatPlain
{
    internal sealed record Alone(TypeRef Item)
    {
        internal Stmt Missing(bool orDefault, ThrowKind kind, string? parameter) =>
            orDefault ? Terms.Give(new DefaultOf(Item)) : new Throw(kind, parameter);
    }

    internal static ImmutableArray<Stmt> Answer(AnswerContext c, ConcatFold f) =>
        Answer(c, new Alone(f.Item), Terms.Ref(f.Current));

    internal static ImmutableArray<Stmt> Answer(AnswerContext c, Alone f, Expr plain)
    {
        return c.Plan.Terminal switch
        {
            CountT { Long: true } => ConcatStream.Single(c, plain),
            CountT => Terms.Block(Terms.Give(Terms.Length(plain))),
            AnyT => Terms.Block(Terms.Give(Terms.Differs(Terms.Length(plain), Terms.Num(0)))),
            FirstT t => First(f, plain, t.OrDefault),
            LastT t => Last(c, f, plain, t.OrDefault),
            ElementAtT t => ElementAt(c, f, plain, t.OrDefault),
            ContainsT => Terms.Block(Terms.Give(new CollectionContains(plain, c.ValueRef))),
            ToArrayT => ToArray(c, f, plain),
            _ => Terms.Block(Terms.Give(new NewListOf(f.Item, plain))),
        };
    }

    private static ImmutableArray<Stmt> First(Alone f, Expr plain, bool orDefault)
    {
        var first = Terms.Give(Terms.At(plain, Terms.Num(0)));
        var found = Terms.When(Terms.Over(Terms.Length(plain), Terms.Num(0)), first);
        return Terms.Block(found, f.Missing(orDefault, ThrowKind.NoElements, null));
    }

    private static ImmutableArray<Stmt> Last(AnswerContext c, Alone f, Expr plain, bool orDefault)
    {
        var length = c.Builder.NewLocal("length", Terms.Int);
        var read = Terms.At(plain, Terms.Minus(Terms.Ref(length), Terms.Num(1)));
        return Terms.Block(c.Builder.DeclareLocal(length, Terms.Length(plain)),
            Terms.When(Terms.Over(Terms.Ref(length), Terms.Num(0)), Terms.Give(read)),
            f.Missing(orDefault, ThrowKind.NoElements, null));
    }

    private static ImmutableArray<Stmt> ElementAt(AnswerContext c, Alone f, Expr plain, bool orDefault)
    {
        if (!orDefault) return Terms.Block(Terms.Give(Terms.At(plain, c.ValueRef)));
        var inside = Terms.Below(c.ValueRef, Terms.Length(plain));
        return Terms.Block(Terms.When(inside, Terms.Give(Terms.At(plain, c.ValueRef))),
            f.Missing(true, ThrowKind.ArgumentOutOfRange, null));
    }

    private static ImmutableArray<Stmt> ToArray(AnswerContext c, Alone f, Expr plain)
    {
        var count = c.Builder.NewLocal("count", Terms.Int);
        var result = c.Builder.NewLocal("result", AnswerContext.ArrayOf(c.Plan.Source.Element));
        var copy = Terms.Block(c.Builder.DeclareLocal(result, new NewArray(f.Item, Terms.Ref(count))),
            new CopyToArray(plain, Terms.Ref(result), Terms.Num(0)), Terms.Give(Terms.Ref(result)));
        return Terms.Block(c.Builder.DeclareLocal(count, Terms.Length(plain)),
            new If(Terms.Differs(Terms.Ref(count), Terms.Num(0)), copy, []), Terms.Give(new EmptyArrayOf(f.Item)));
    }
}

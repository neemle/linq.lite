using System.Collections.Immutable;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class ConcatAnswers
{
    internal static (LocalVar Total, ImmutableArray<Stmt> Body) Total(AnswerContext c, ConcatFold f)
    {
        var b = c.Builder;
        var total = b.NewLocal("total", Terms.Int);
        var index = b.NewLocal("index", Terms.Int);
        var first = b.NewLocal("firstCount", Terms.Int);
        var second = b.NewLocal("secondCount", Terms.Int);
        var tail = Terms.Sum(Terms.Ref(total), Terms.Sum(Terms.Ref(first), Terms.Ref(second)));
        var step = Terms.Block(Terms.Set(total, Terms.Sum(Terms.Ref(total), Terms.Length(f.Part(Terms.Ref(index))))),
            Terms.Bump(index, -1));
        return (total, Terms.Block(b.DeclareLocal(total, Terms.Num(0)),
            b.DeclareLocal(index, Terms.Minus(f.N, Terms.Num(1))),
            new WhileLoop(b.NewLevel(), Terms.AtLeast(Terms.Ref(index), Terms.Num(2)), step),
            b.DeclareLocal(first, Terms.Length(f.Part(Terms.Num(0)))),
            b.DeclareLocal(second, Terms.Length(f.Part(Terms.Num(1)))),
            Terms.Set(total, tail)));
    }

    internal static ImmutableArray<Stmt> Count(AnswerContext c, ConcatFold f, bool any)
    {
        var (total, body) = Total(c, f);
        var value = any ? Terms.Differs(Terms.Ref(total), Terms.Num(0)) : Terms.Ref(total);
        return body.Add(Terms.Give(value));
    }

    internal static ImmutableArray<Stmt> First(AnswerContext c, ConcatFold f, bool orDefault)
    {
        var b = c.Builder;
        var index = b.NewLocal("index", Terms.Int);
        var part = b.NewLocal("part", f.View);
        var found = Terms.When(Terms.Over(Terms.Length(Terms.Ref(part)), Terms.Num(0)),
            Terms.Give(Terms.At(Terms.Ref(part), Terms.Num(0))));
        var step = Terms.Block(b.DeclareLocal(part, f.Part(Terms.Ref(index))), found, Terms.Bump(index, 1));
        var loop = new WhileLoop(b.NewLevel(), Terms.Less(Terms.Ref(index), f.N), step);
        var missing = Missing(f, orDefault, ThrowKind.NoElements, null);
        return Terms.Block(b.DeclareLocal(index, Terms.Num(0)), loop, missing);
    }

    internal static ImmutableArray<Stmt> Last(AnswerContext c, ConcatFold f, bool orDefault)
    {
        var b = c.Builder;
        var index = b.NewLocal("index", Terms.Int);
        var part = b.NewLocal("part", f.View);
        var length = b.NewLocal("length", Terms.Int);
        var last = Terms.When(Terms.Over(Terms.Ref(length), Terms.Num(0)),
            Terms.Give(Terms.At(Terms.Ref(part), Terms.Minus(Terms.Ref(length), Terms.Num(1)))));
        var step = Terms.Block(b.DeclareLocal(part, f.Part(Terms.Ref(index))),
            b.DeclareLocal(length, Terms.Length(Terms.Ref(part))), last, Terms.Bump(index, -1));
        var loop = new WhileLoop(b.NewLevel(), Terms.AtLeast(Terms.Ref(index), Terms.Num(0)), step);
        return Terms.Block(b.DeclareLocal(index, Terms.Minus(f.N, Terms.Num(1))), loop,
            Missing(f, orDefault, ThrowKind.NoElements, null));
    }

    internal static ImmutableArray<Stmt> ElementAt(AnswerContext c, ConcatFold f, bool orDefault)
    {
        var b = c.Builder;
        var at = b.NewLocal("at", Terms.Int);
        var index = b.NewLocal("index", Terms.Int);
        var part = b.NewLocal("part", f.View);
        var length = b.NewLocal("length", Terms.Int);
        var read = Terms.Give(Terms.At(Terms.Ref(part), Terms.Ref(at)));
        var hit = Terms.When(Terms.Less(Terms.Ref(at), Terms.Ref(length)), read);
        var step = Terms.Block(b.DeclareLocal(part, f.Part(Terms.Ref(index))),
            b.DeclareLocal(length, Terms.Length(Terms.Ref(part))), hit,
            Terms.Set(at, Terms.Minus(Terms.Ref(at), Terms.Ref(length))), Terms.Bump(index, 1));
        var loop = new WhileLoop(b.NewLevel(), Terms.Less(Terms.Ref(index), f.N), step);
        var walk = Terms.When(Terms.AtLeast(Terms.Ref(at), Terms.Num(0)), b.DeclareLocal(index, Terms.Num(0)), loop);
        var missing = Missing(f, orDefault, ThrowKind.ArgumentOutOfRange, "index");
        return Terms.Block(b.DeclareLocal(at, c.ValueRef), walk, missing);
    }

    internal static ImmutableArray<Stmt> Contains(AnswerContext c, ConcatFold f)
    {
        var b = c.Builder;
        var index = b.NewLocal("index", Terms.Int);
        var found = Terms.Give(new BoolConst(true));
        var test = Terms.When(new CollectionContains(f.Part(Terms.Ref(index)), c.ValueRef), found);
        var step = Terms.Block(test, Terms.Bump(index, -1));
        var loop = new WhileLoop(b.NewLevel(), Terms.AtLeast(Terms.Ref(index), Terms.Num(2)), step);
        return Terms.Block(b.DeclareLocal(index, Terms.Minus(f.N, Terms.Num(1))), loop,
            Terms.When(new CollectionContains(f.Part(Terms.Num(0)), c.ValueRef), Terms.Give(new BoolConst(true))),
            Terms.Give(new CollectionContains(f.Part(Terms.Num(1)), c.ValueRef)));
    }

    private static Stmt Missing(ConcatFold f, bool orDefault, ThrowKind kind, string? parameter) =>
        orDefault ? Terms.Give(new DefaultOf(f.Item)) : new Throw(kind, parameter);
}

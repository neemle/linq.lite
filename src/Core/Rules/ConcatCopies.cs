using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Core.Rules;

internal static class ConcatCopies
{
    internal static ImmutableArray<Stmt> ToArray(AnswerContext c, ConcatFold f)
    {
        var pair = Pair(c, f);
        var many = Many(c, f);
        if (f.IsPair) return pair;
        if (!f.Folds) return many;
        return Terms.Block(new If(Terms.Same(f.N, Terms.Num(2)), pair, many));
    }

    private static ImmutableArray<Stmt> Pair(AnswerContext c, ConcatFold f)
    {
        var b = c.Builder;
        var firstCount = b.NewLocal("firstCount", Terms.Int);
        var result = b.NewLocal("result", AnswerContext.ArrayOf(c.Plan.Source.Element));
        var size = Terms.Sum(Terms.Ref(firstCount), Terms.Length(f.Part(Terms.Num(1))));
        return Terms.Block(b.DeclareLocal(firstCount, Terms.Length(f.Part(Terms.Num(0)))),
            b.DeclareLocal(result, new NewArray(f.Item, size)),
            new CopyToArray(f.Part(Terms.Num(0)), Terms.Ref(result), Terms.Num(0)),
            new CopyToArray(f.Part(Terms.Num(1)), Terms.Ref(result), Terms.Ref(firstCount)),
            Terms.Give(Terms.Ref(result)));
    }

    private static ImmutableArray<Stmt> Many(AnswerContext c, ConcatFold f)
    {
        var b = c.Builder;
        var (total, counted) = ConcatAnswers.Total(c, f);
        var array = b.NewLocal("array", AnswerContext.ArrayOf(c.Plan.Source.Element));
        var at = b.NewLocal("at", Terms.Int);
        var second = b.NewLocal("secondCount", Terms.Int);
        var empty = Terms.When(Terms.Same(Terms.Ref(total), Terms.Num(0)), Terms.Give(new EmptyArrayOf(f.Item)));
        var secondCopy = Terms.When(Terms.Over(Terms.Ref(second), Terms.Num(0)),
            new CopyToArray(f.Part(Terms.Num(1)), Terms.Ref(array),
                Terms.CheckedMinus(Terms.Ref(at), Terms.Ref(second))));
        var firstCopy = Terms.When(Terms.Over(Terms.Ref(at), Terms.Ref(second)),
            new CopyToArray(f.Part(Terms.Num(0)), Terms.Ref(array), Terms.Num(0)));
        return Terms.Block([.. counted, empty, b.DeclareLocal(array, new NewArray(f.Item, Terms.Ref(total))),
            b.DeclareLocal(at, new ReadCount(Terms.Ref(array), SourceKind.Array)), .. Tail(c, f, array, at),
            b.DeclareLocal(second, Terms.Length(f.Part(Terms.Num(1)))), secondCopy, firstCopy,
            Terms.Give(Terms.Ref(array))]);
    }

    private static ImmutableArray<Stmt> Tail(AnswerContext c, ConcatFold f, LocalVar array, LocalVar at)
    {
        var b = c.Builder;
        var index = b.NewLocal("index", Terms.Int);
        var length = b.NewLocal("length", Terms.Int);
        var copy = Terms.When(Terms.Over(Terms.Ref(length), Terms.Num(0)),
            Terms.Set(at, Terms.CheckedMinus(Terms.Ref(at), Terms.Ref(length))),
            new CopyToArray(f.Part(Terms.Ref(index)), Terms.Ref(array), Terms.Ref(at)));
        var size = Terms.Length(f.Part(Terms.Ref(index)));
        var step = Terms.Block(b.DeclareLocal(length, size), copy, Terms.Bump(index, -1));
        var loop = new WhileLoop(b.NewLevel(), Terms.AtLeast(Terms.Ref(index), Terms.Num(2)), step);
        return Terms.Block(b.DeclareLocal(index, Terms.Minus(f.N, Terms.Num(1))), loop);
    }

    internal static ImmutableArray<Stmt> ToList(AnswerContext c, ConcatFold f)
    {
        var b = c.Builder;
        var (total, counted) = ConcatAnswers.Total(c, f);
        var list = b.NewLocal("list", AnswerContext.ListOf(c.Plan.Source.Element));
        var index = b.NewLocal("index", Terms.Int);
        var add = new ListAddRange(list, f.Part(Terms.Ref(index)), f.Item);
        var step = Terms.Block(add, Terms.Bump(index, 1));
        var loop = new WhileLoop(b.NewLevel(), Terms.Less(Terms.Ref(index), f.N), step);
        return Terms.Block([.. counted, b.DeclareLocal(list, new NewList(f.Item, Terms.Ref(total))),
            b.DeclareLocal(index, Terms.Num(0)), loop, Terms.Give(Terms.Ref(list))]);
    }
}

using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Core.Rules;

internal static class ConcatStream
{
    internal static ImmutableArray<Stmt> Single(AnswerContext c, Expr plain)
    {
        var leaf = new Enumerate(plain, SourceKind.Sequence, AnswerContext.T(c.Plan.Source.Element));
        return ProducerFold.Fold(c.Builder, leaf, new ConsumeCount(Long: true)).Body;
    }

    internal static ImmutableArray<Stmt> LongCount(AnswerContext c, ConcatFold f)
    {
        var b = c.Builder;
        var item = b.NewLocal("item", f.Item);
        var state = new ProducerFold.FoldState(b, f.Item, item);
        var tail = FoldConsumers.Apply(state, new ConsumeCount(Long: true));
        var type = new TypeRef($"global::System.Collections.Generic.IEnumerator<{c.Plan.Source.Element.Display}>");
        var enumerator = b.NewLocal("enumerator", type);
        var index = b.NewLocal("index", Terms.Int);
        var inner = new WhileLoop(b.NewLevel(), new MoveNextOf(enumerator),
            [b.DeclareLocal(item, new CurrentOf(enumerator)), .. state.Body]);
        var part = Terms.Block(Terms.Set(enumerator, new GetEnumeratorOf(f.Part(Terms.Ref(index)), f.Item)), inner,
            Terms.Bump(index, 1), new DisposeEnumerator(enumerator),
            Terms.When(Terms.Same(Terms.Ref(index), f.N), Terms.Set(enumerator, new NullConst())));
        var outer = new WhileLoop(b.NewLevel(), Terms.Less(Terms.Ref(index), f.N), part);
        var held = Terms.When(new IsNull(Terms.Ref(enumerator), true), new DisposeEnumerator(enumerator));
        var guarded = new TryFinally([outer], [held]);
        var declare = Terms.Block(b.DeclareLocal(enumerator, new NullConst()), b.DeclareLocal(index, Terms.Num(0)));
        return ProducerFold.Around(tail, [.. state.Before, .. declare, guarded, .. tail.After]).Body;
    }
}

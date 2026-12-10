using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class ConcatCompiler
{
    internal static (Folded Folded, string Rung) Compile(AnswerContext c)
    {
        if (ConcatLead.Applies(c.Plan)) return ConcatLead.Compile(c);
        var f = new ConcatFold(c);
        List<Stmt> body = [.. f.Before()];
        if (f.Folds)
            body.Add(new If(Terms.Same(f.N, Terms.Num(1)), ConcatPlain.Answer(c, f.Item, Terms.Ref(f.Current)), []));
        body.AddRange(f.Allocate());
        body.AddRange(Many(c, f));
        return (new Folded([.. body], Returns(c, f.Item)), Rung(c));
    }

    private static IEnumerable<Stmt> Many(AnswerContext c, ConcatFold f) => c.Plan.Terminal switch
    {
        CountT { Long: true } => ConcatStream.LongCount(c, f),
        CountT => ConcatAnswers.Count(c, f, false),
        AnyT => ConcatAnswers.Count(c, f, true),
        FirstT t => ConcatAnswers.First(c, f, t.OrDefault),
        LastT t => ConcatAnswers.Last(c, f, t.OrDefault),
        ElementAtT t => ConcatAnswers.ElementAt(c, f, t.OrDefault),
        ContainsT => ConcatAnswers.Contains(c, f),
        ToArrayT => ConcatCopies.ToArray(c, f),
        ToListT => ConcatCopies.ToList(c, f),
        _ => throw new RuleStop(null, "the terminal is not registered"),
    };

    internal static TypeRef Returns(AnswerContext c, TypeRef item) => c.Plan.Terminal switch
    {
        CountT { Long: true } => Terms.Long,
        CountT => Terms.Int,
        AnyT or ContainsT => Terms.Bool,
        ToArrayT => new TypeRef(item.Display + "[]"),
        ToListT => new TypeRef(RuntimeNames.ListOf(item.Display)),
        _ => item,
    };

    internal static string Rung(AnswerContext c) =>
        "Concat.SpeedOpt.cs: the iterator answers from its operands, an empty array operand is the other one ("
        + Registry.TerminalName(c.Plan.Terminal) + ")";
}

using System.Collections.Immutable;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

internal static class ConcatRules
{
    internal static bool Has(QueryPlan plan) => plan.Operators.Any(o => o is ConcatOp);

    internal static void Verify(QueryPlan plan)
    {
        if (Has(plan)) Check(plan);
    }

    internal static void Check(QueryPlan plan)
    {
        if (ConcatLead.Applies(plan)) ConcatLead.Check(plan);
        else CheckRun(plan);
    }

    private static void CheckRun(QueryPlan plan)
    {
        if (plan.Operators.Any(o => o is not ConcatOp))
            throw new RuleStop(null, "an operator beside Concat has no rule in front of or behind a Concat yet");
        if (plan.Operators.Length >= ConcatLimit.Most)
            throw new RuleStop(null, ConcatLimit.Reason);
        if (!Collection(plan.Source)) throw Declined("the first operand", plan.Source);
        foreach (var op in plan.Operators.OfType<ConcatOp>())
            if (!Collection(op.Class)) throw Declined("a second operand", op.Class);
        if (!Registered(plan.Terminal)) throw new RuleStop(null, "the terminal after a Concat has no rule yet");
    }

    private static bool Collection(Source source) => source is ArraySource or ListSource or UserSealedIListSource;

    private static bool Registered(Terminal terminal) => terminal switch
    {
        CountT t => t.Predicate == null,
        AnyT t => t.Predicate == null,
        FirstT t => t.Predicate == null,
        LastT t => t.Predicate == null,
        ElementAtT or ContainsT or ToArrayT or ToListT => true,
        _ => false,
    };

    private static RuleStop Declined(string what, Source source) => new(new Reason(new BclRef("Concat.cs", "Concat"),
        what + " has a class that its static type does not fix (" + Describe(source)
        + "): IsEmptyArray, TryGetNonEnumeratedCount and the Iterator trait are decided by its run-time class"), null);

    private static string Describe(Source source) => source is OpaqueSource ? "an interface" : "a collection";

    internal static Resolved Chain(QueryPlan plan)
    {
        if (ConcatLead.Applies(plan)) return ConcatLead.Chain(plan);
        ImmutableArray<string> chain = ["Concat2Iterator", .. plan.Operators.Skip(1).Select(_ => "ConcatNIterator")];
        return new Resolved(plan.Source, null, chain);
    }
}

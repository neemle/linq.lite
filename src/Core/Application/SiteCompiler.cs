// The application service of docs/design-stage-composition.md, 2.3: a plan in, an outcome out.
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Core.Ports;
using Neemle.LinqLite.Core.Rules;

namespace Neemle.LinqLite.Core.Application;

/// <summary>
/// Compiles one plan: the registry decides whether the rules answer it, the resolver builds the BCL object graph, the ladder of the terminal turns it into the statements, and the checks the BCL makes at call time (the null checks, in call order) come first. Pure and deterministic: the same plan gives the same
/// outcome, with evidence that says which classes the BCL would have built and which rung the terminal took.
/// </summary>
public static class SiteCompiler
{
    public static SiteOutcome Compile(QueryPlan plan, IEvidenceSink? sink = null)
    {
        var outcome = Run(plan);
        sink?.Record(outcome.Evidence);
        return outcome;
    }

    /// <summary>
    /// Compiles the units of a plan set in order, inner first (2.6). A unit that is not compiled declines the set: the outer chain then keeps the BCL call over the BCL inner, as the old planner did. Every unit records its evidence, those after the failing
    /// one are not compiled and are not recorded.
    /// </summary>
    public static SetOutcome CompileAll(PlanSet set, IEvidenceSink? sink = null)
    {
        var done = ImmutableArray.CreateBuilder<UnitOutcome>();
        foreach (var unit in set.Units)
        {
            var outcome = Compile(unit.Plan, sink);
            done.Add(new UnitOutcome(unit, outcome));
            if (outcome is not Compiled) return new SetOutcome(done.ToImmutable(), false);
        }
        return new SetOutcome(done.ToImmutable(), true);
    }

    private static SiteOutcome Run(QueryPlan plan)
    {
        var chain = ImmutableArray.CreateBuilder<string>();
        chain.Add(plan.Source.Element.Display + " " + SourceName(plan.Source));
        try
        {
            Registry.CheckShape(plan);
            var resolved = Resolve(plan);
            chain.AddRange(resolved.Chain);
            Registry.CheckSource(plan);
            var builder = new ProgramBuilder();
            var context = new AnswerContext(builder, plan);
            foreach (var capture in plan.Captures) builder.AddParameter(capture.Name, new TypeRef(capture.Type.Display), exact: true);
            var checks = Declare(builder, context, plan);
            var (folded, rung) = Answer(context, resolved);
            var program = builder.Build(folded.Returns, checks, folded.Body, plan.TypeParameters.Select(p => new TypeParameterDecl(p.Name, p.Constraints)));
            // The elisions (3.5) come after the ladder has answered: a plan the BCL rules decline stays declined, and the rung the elision replaces stays in the evidence.
            var elisions = ImmutableArray<string>.Empty;
            var captured = default(ImmutableArray<string>);
            if (VectorPredicateElision.TryApply(plan, out var notApplied) is { } vector)
            {
                (program, captured, elisions) = (vector.Program, vector.Captures, ["vector predicate: " + VectorPredicateElision.Justification]);
            }
            else if (notApplied != null) elisions = [notApplied];
            return new Compiled(program, Evidence(plan, chain, [rung], SiteEvidence.CompiledStatus, null, elisions), captured);
        }
        catch (RuleStop stop) when (stop.Reason != null)
        {
            return new Declined(stop.Reason, Evidence(plan, chain, [], SiteEvidence.DeclinedStatus, stop.Reason.Source + ": " + stop.Reason.Why));
        }
        catch (RuleStop stop)
        {
            return new OutOfScope(stop.OutOfScope ?? "", Evidence(plan, chain, [], SiteEvidence.OutOfScopeStatus, stop.OutOfScope));
        }
    }

    private static Resolved Resolve(QueryPlan plan) =>
        ConcatRules.Has(plan) ? ConcatRules.Chain(plan) : Resolver.Resolve(plan);

    private static (Folded Folded, string Rung) Answer(AnswerContext context, Resolved resolved) =>
        ConcatRules.Has(context.Plan) ? ConcatCompiler.Compile(context) : Ladders.Compile(context, resolved);

    private static SiteEvidence Evidence(QueryPlan plan, ImmutableArray<string>.Builder chain, ImmutableArray<string> rungs, string status, string? reason, ImmutableArray<string> elisions = default) =>
        new(plan.Context.Site, chain.ToImmutable(), rungs, elisions.IsDefault ? [] : elisions, status, reason);

    private static string SourceName(Source source) => source switch
    {
        ArraySource => "[]",
        ListSource => "List",
        UserSealedIListSource user => user.TypeName,
        UserSealedCollectionSource user => user.TypeName,
        _ => "IEnumerable",
    };

    // The slots in plan order, and the checks the BCL runs when each operator is called: the source first, then the lambda of each call (a local function cannot be null, so the lowering drops the check of an inlined slot).
    private static ImmutableArray<Stmt> Declare(ProgramBuilder builder, AnswerContext context, QueryPlan plan)
    {
        var checks = new List<Stmt> { new NullCheck(context.SourceRef, FirstCheckName(plan)) };
        foreach (var op in plan.Operators)
        {
            checks.AddRange(OperandChecks(context, op));
            // Append and Prepend take a value, not a lambda, and make no check (AppendPrepend.cs checks only the source).
            if (TakesNoLambda(op)) continue;
            var (slot, name) = op switch { WhereOp w => (w.Predicate, "predicate"), SelectOp s => (s.Selector, "selector"), _ => throw new InvalidOperationException() };
            Add(builder, checks, slot, name);
        }
        foreach (var (slot, name) in TerminalSlots.Of(plan.Terminal)) Add(builder, checks, slot, name);
        // SequenceEqual.cs checks `first` and then `second` before anything else, the comparer may be null.
        if (plan.Terminal is SequenceEqualT) checks.Add(new NullCheck(new ParameterRef(context.Value!), "second"));
        return [.. checks];
    }

    private static Stmt Conversion(AnswerContext context, ConcatOp op)
    {
        var local = context.Builder.NewLocal("operand", new TypeRef(AnswerContext.SourceType(op.Class)));
        var declared = context.Builder.DeclareLocal(local, new ConvertTo(context.OperatorValue(op.Second), local.Type));
        context.Convert(op.Second, local);
        return declared;
    }

    private static IEnumerable<Stmt> OperandChecks(AnswerContext context, Operator op)
    {
        if (op is not ConcatOp concat) return [];
        return concat.Argument == null
            ? [new NullCheck(context.OperatorValue(concat.Second), "second")]
            : [Conversion(context, concat), new NullCheck(context.OperatorValue(concat.Second), "second")];
    }

    private static bool TakesNoLambda(Operator op) => op is AppendOp or PrependOp or DefaultIfEmptyOp or ConcatOp;

    private static string FirstCheckName(QueryPlan plan) =>
        plan.Terminal is SequenceEqualT || plan.Operators.FirstOrDefault() is ConcatOp ? "first" : "source";

    private static void Add(ProgramBuilder builder, List<Stmt> checks, LambdaSlot slot, string name)
    {
        builder.AddSlot(slot.Id, new TypeRef($"global::System.Func<{slot.Input.Display}, {(slot.Input2 == null ? "" : slot.Input2.Display + ", ")}{slot.Output.Display}>"), slot.Inline);
        checks.Add(new NullCheck(new SlotRef(slot.Id), name));
    }
}

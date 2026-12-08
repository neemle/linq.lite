// The programmatic front of docs/design-stage-composition.md, 2.2 and 16.1: a generator that embeds the library builds the same plan the Roslyn front reads, with no syntax tree.
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Core.Plan;

/// <summary>
/// `PlanBuilder.From(source).Where().Select(output).ToArray()`: each lambda argument is a slot the builder numbers in plan order (the front does the same), typed by the element the chain has at that point. The builder holds the chain so far and
/// builds the plan with the terminal call.
/// </summary>
public sealed class PlanBuilder
{
    private readonly Source source;
    private readonly PlanContext context;
    private readonly List<Operator> operators = [];
    private ElementType element;
    private int slots;

    private PlanBuilder(Source source, PlanContext context)
    {
        this.source = source;
        this.context = context;
        element = source.Element;
    }

    public static PlanBuilder From(Source source, SiteId? site = null, bool @checked = false) => new(source, new PlanContext(site ?? new SiteId(1), @checked));

    private LambdaSlot Lambda(ElementType output, PredicateFact? fact = null) => new(new SlotId(slots++), element, output, fact);

    /// <summary>`Where` with a predicate; <paramref name="fact"/> is what the generator knows of it (3.6): an <see cref="IntPredicate"/> lets the vector elision read an int array a vector at a time.</summary>
    public PlanBuilder Where(PredicateFact? fact = null) => Add(new WhereOp(Lambda(new ElementType("bool"), fact)));

    public PlanBuilder Select(ElementType output)
    {
        var selector = Lambda(output);
        operators.Add(new SelectOp(selector));
        element = output;
        return this;
    }

    private PlanBuilder Add(Operator op)
    {
        operators.Add(op);
        return this;
    }

    private QueryPlan Build(Terminal terminal) => new(context, source, [.. operators], terminal);

    private LambdaSlot? Predicate(bool withPredicate, PredicateFact? fact = null) => withPredicate ? Lambda(new ElementType("bool"), fact) : null;

    public QueryPlan Count(bool withPredicate = false, PredicateFact? fact = null) => Build(new CountT(Predicate(withPredicate, fact)));

    public QueryPlan Any(bool withPredicate = false, PredicateFact? fact = null) => Build(new AnyT(Predicate(withPredicate, fact)));

    public QueryPlan All(PredicateFact? fact = null) => Build(new AllT(Lambda(new ElementType("bool"), fact)));

    public QueryPlan First(bool orDefault = false, bool withPredicate = false, PredicateFact? fact = null) => Build(new FirstT(orDefault, Predicate(withPredicate, fact)));

    public QueryPlan Last(bool orDefault = false, bool withPredicate = false, PredicateFact? fact = null) => Build(new LastT(orDefault, Predicate(withPredicate, fact)));

    /// <summary>`Single` or `SingleOrDefault`, with a predicate and with the `defaultValue` overload when asked.</summary>
    public QueryPlan Single(bool orDefault = false, bool withPredicate = false, bool withDefault = false, PredicateFact? fact = null) =>
        Build(new SingleT(orDefault, Predicate(withPredicate, fact), withDefault ? new ValueSlot("defaultValue", element) : null));

    public QueryPlan ElementAt(bool orDefault = false) => Build(new ElementAtT(new ValueSlot("index", new ElementType("int")), orDefault));

    public QueryPlan Contains() => Build(new ContainsT(new ValueSlot("value", element)));

    private LambdaSlot? Selector(string kind, bool withSelector, bool nullable) => withSelector ? Lambda(new ElementType(kind + (nullable ? "?" : ""))) : null;

    /// <summary>`Sum` over <paramref name="kind"/> (int, long, float, double or decimal): the overload over `IEnumerable&lt;kind&gt;`, or with a selector of that result type.</summary>
    public QueryPlan Sum(string kind, bool withSelector = false, bool nullable = false) => Build(new SumT(kind, Selector(kind, withSelector, nullable), nullable));

    public QueryPlan Average(string kind, bool withSelector = false, bool nullable = false) => Build(new AverageT(kind, Selector(kind, withSelector, nullable), nullable));

    public QueryPlan Min(string kind, bool withSelector = false, bool nullable = false) => Build(new MinT(kind, Selector(kind, withSelector, nullable), nullable));

    public QueryPlan Max(string kind, bool withSelector = false, bool nullable = false) => Build(new MaxT(kind, Selector(kind, withSelector, nullable), nullable));

    public QueryPlan ToArray() => Build(new ToArrayT());

    public QueryPlan ToList() => Build(new ToListT());
}

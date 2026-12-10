// The BCL rules of docs/design-stage-composition.md, 3 to 5, written against v10.0.0 System.Linq (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>What the rules of one site share: the program being built, the source parameter and the value parameter of the terminal, and the small constructors of the language they all use (a call of a slot, the calls of a combined predicate or selector).</summary>
internal sealed class AnswerContext
{
    internal static readonly TypeRef Int = new("int");
    internal static readonly TypeRef Bool = new("bool");

    internal AnswerContext(ProgramBuilder builder, QueryPlan plan)
    {
        Builder = builder;
        Plan = plan;
        packed = PackedRun.Applies(plan);
        Source = packed
            ? builder.AddParameter("parts", new TypeRef(PackedRun.ArrayType(plan.Source.Element.Display)))
            : builder.AddParameter("source", new TypeRef(SourceType(plan.Source)));
        foreach (var op in plan.Operators)
            if (op is AppendOp { Element: var appended }) values[appended.Name] = builder.AddParameter(appended.Name, new TypeRef(appended.Type.Display));
            else if (op is PrependOp { Element: var prepended }) values[prepended.Name] = builder.AddParameter(prepended.Name, new TypeRef(prepended.Type.Display));
            else if (op is DefaultIfEmptyOp { Default: { } fallback }) values[fallback.Name] = builder.AddParameter(fallback.Name, new TypeRef(fallback.Type.Display));
        DeclareConcatOperands(builder, plan);
        Value = plan.Terminal switch
        {
            ElementAtT at => builder.AddParameter(at.Index.Name, new TypeRef(at.Index.Type.Display)),
            ContainsT contains => builder.AddParameter(contains.Value.Name, new TypeRef(contains.Value.Type.Display)),
            ExtremeT { Comparer: { } comparer } => builder.AddParameter(comparer.Name, new TypeRef(comparer.Type.Display)),
            ExtremeByT { Comparer: { } comparer } => builder.AddParameter(comparer.Name, new TypeRef(comparer.Type.Display)),
            AggregateT { Seed: { } seed } => builder.AddParameter(seed.Name, new TypeRef(seed.Type.Display)),
            SingleT { Default: { } fallback } => builder.AddParameter(fallback.Name, new TypeRef(fallback.Type.Display)),
            ToHashSetT { Comparer: { } comparer } => builder.AddParameter(comparer.Name, new TypeRef(comparer.Type.Display)),
            ToDictionaryT { Comparer: { } comparer } => builder.AddParameter(comparer.Name, new TypeRef(comparer.Type.Display)),
            SequenceEqualT second => builder.AddParameter(second.Second.Name, new TypeRef(second.Second.Type.Display)),
            _ => null,
        };
        Value2 = plan.Terminal is SequenceEqualT { Comparer: { } equality } ? builder.AddParameter(equality.Name, new TypeRef(equality.Type.Display)) : null;
    }

    private void DeclareConcatOperands(ProgramBuilder builder, QueryPlan plan)
    {
        var place = 0;
        foreach (var concat in plan.Operators.OfType<ConcatOp>())
            if (packed) places[concat.Second.Name] = ++place;
            else values[concat.Second.Name] = builder.AddParameter(
                concat.Second.Name, new TypeRef(SourceType(concat.Class)));
    }

    private AnswerContext(AnswerContext shared, QueryPlan plan)
    {
        Builder = shared.Builder;
        Plan = plan;
        Source = shared.Source;
        Value = shared.Value;
        Value2 = shared.Value2;
        values = shared.values;
        packed = shared.packed;
        places = shared.places;
        ValueOverride = shared.ValueOverride;
    }

    /// <summary>The same program and parameters, answering another plan of the same site (the chain of an array with no item, and the chain of an array with items).</summary>
    internal AnswerContext Over(QueryPlan plan) => new(this, plan);

    private readonly Dictionary<string, Parameter> values = [];

    private readonly bool packed;

    private readonly Dictionary<string, int> places = [];

    internal Parameter? ParameterOf(ValueSlot slot) => values.GetValueOrDefault(slot.Name);

    /// <summary>The parameter that holds the value of an Append or a Prepend.</summary>
    internal Expr OperatorValue(ValueSlot slot) => packed && places.TryGetValue(slot.Name, out var place)
        ? new ReadAt(new ParameterRef(Source), new IntConst(place), SourceKind.Array)
        : new ParameterRef(values[slot.Name]);

    internal ProgramBuilder Builder { get; }

    internal QueryPlan Plan { get; }

    internal Parameter Source { get; }

    internal Parameter? Value { get; }

    /// <summary>The second value of the terminal (the comparer of SequenceEqual, which follows the second sequence).</summary>
    internal Parameter? Value2 { get; }

    internal Expr? Value2Ref => Value2 == null ? null : new ParameterRef(Value2);

    internal Expr SourceRef => packed
        ? new ReadAt(new ParameterRef(Source), new IntConst(0), SourceKind.Array)
        : new ParameterRef(Source);

    /// <summary>A value the rules put in the place of the terminal's own while they compile a sub-answer (the index of an ElementAt behind a Prepend is one less).</summary>
    internal Expr? ValueOverride { get; set; }

    internal Expr ValueRef => ValueOverride ?? new ParameterRef(Value ?? throw new InvalidOperationException("the terminal takes no value"));

    internal static TypeRef T(ElementType type) => new(type.Display);

    internal static TypeRef ArrayOf(ElementType type) => new(type.Display + "[]");

    internal static TypeRef ListOf(ElementType type) => new(RuntimeNames.ListOf(type.Display));

    internal static string SourceType(Source source) => source switch
    {
        ArraySource => source.Element.Display + "[]",
        ListSource => RuntimeNames.ListOf(source.Element.Display),
        UserSealedIListSource => "global::System.Collections.Generic.IList<" + source.Element.Display + ">",
        OpaqueSource { IsList: true } => "global::System.Collections.Generic.IList<" + source.Element.Display + ">",
        _ => "global::System.Collections.Generic.IEnumerable<" + source.Element.Display + ">",
    };

    /// <summary>The call of a lambda slot with one argument.</summary>
    internal static Expr Call(LambdaSlot slot, Expr argument) => new CallSlot(slot.Id, [argument]);

    /// <summary>The selectors of a node applied to a value, inner first, as `CombineSelectors` nests them.</summary>
    internal static Expr Select(ImmutableArray<LambdaSlot> selectors, Expr value)
    {
        foreach (var selector in selectors) value = Call(selector, value);
        return value;
    }

    /// <summary>The predicates of a node on a value, all of them, in order, with the short circuit of `CombinePredicates`.</summary>
    internal static Expr Test(ImmutableArray<LambdaSlot> predicates, Expr value)
    {
        Expr result = Call(predicates[0], value);
        for (var i = 1; i < predicates.Length; i++) result = new Binary(BinaryOp.And, result, Call(predicates[i], value));
        return result;
    }

    internal static ImmutableArray<SlotId> Ids(ImmutableArray<LambdaSlot> slots) => [.. slots.Select(s => s.Id)];
}

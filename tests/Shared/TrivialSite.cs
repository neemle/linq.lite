using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

// The trivial sites of the tests of PR 1b: a chain of Where, Select, Skip and Take over one source with one of four consumers, built the way a front builds a program (ProgramBuilder, then the fold). Core.Tests runs them in an interpreter against System.Linq;
// Emit.Tests lowers and renders them. The lambdas are a small fixed table, available as delegates for the interpreter and as the text of a local function for the emitter.
public enum StepKind { Where, Select, Skip, Take }

public enum ConsumerKind { Count, Any, First, FirstOrDefault }

public readonly record struct StepSpec(StepKind Kind, int Variant)
{
    public override string ToString() => $"{Kind}{Variant}";
}

public sealed record SiteSpec(SourceKind Source, ImmutableArray<StepSpec> Steps, ConsumerKind Consumer)
{
    public override string ToString() => $"{Source}.{string.Join('.', Steps)}.{Consumer}";
}

/// <summary>A built site: the program, the values of its count parameters in parameter order after the source, and which slot holds which lambda.</summary>
public sealed record Site(SiteSpec Spec, Program Program, ImmutableArray<int> Counts, ImmutableArray<(SlotId Slot, StepSpec Step)> Slots);

public static class Lambdas
{
    public static readonly string[] PredicateText = ["value % 2 == 0", "value > 2", "value != 4"];
    public static readonly string[] SelectorText = ["value * 2", "value + 1", "value % 3"];
    public static readonly int[] CountValues = [0, 1, 2, -1, 3];

    public static Func<int, bool> Predicate(int variant) => variant switch { 0 => v => v % 2 == 0, 1 => v => v > 2, _ => v => v != 4 };

    public static Func<int, int> Selector(int variant) => variant switch { 0 => v => v * 2, 1 => v => v + 1, _ => v => v % 3 };
}

public static class TrivialSite
{
    public static readonly TypeRef Int = new("int");

    public static TypeRef SourceType(SourceKind kind) => new(kind switch
    {
        SourceKind.Array => "int[]",
        SourceKind.List => "global::System.Collections.Generic.List<int>",
        _ => "global::System.Collections.Generic.IEnumerable<int>",
    });

    public static Site Build(SiteSpec spec)
    {
        var builder = new ProgramBuilder();
        var source = builder.AddParameter("source", SourceType(spec.Source));
        var counts = new List<int>();
        var slots = new List<(SlotId, StepSpec)>();
        Producer producer = new Enumerate(new ParameterRef(source), spec.Source, Int);
        foreach (var step in spec.Steps) producer = new Pipe(producer, StepOf(builder, step, counts, slots));
        var folded = ProducerFold.Fold(builder, producer, ConsumerOf(spec.Consumer));
        var checks = new Stmt[] { new NullCheck(new ParameterRef(source), "source") };
        return new Site(spec, builder.Build(folded.Returns, checks, folded.Body), [.. counts], [.. slots]);
    }

    private static PipeStep StepOf(ProgramBuilder builder, StepSpec step, List<int> counts, List<(SlotId, StepSpec)> slots)
    {
        switch (step.Kind)
        {
            case StepKind.Where:
                var filter = AddSlot(builder, slots, step, "global::System.Func<int, bool>", $"bool __arg{slots.Count}(int value) => {Lambdas.PredicateText[step.Variant]};");
                return new Filter(filter);
            case StepKind.Select:
                var map = AddSlot(builder, slots, step, "global::System.Func<int, int>", $"int __arg{slots.Count}(int value) => {Lambdas.SelectorText[step.Variant]};");
                return new Map(map, Int);
            default:
                var parameter = builder.AddParameter(step.Kind == StepKind.Skip ? "skipCount" : "takeCount", Int);
                counts.Add(Lambdas.CountValues[step.Variant]);
                return step.Kind == StepKind.Skip ? new SkipCount(new ParameterRef(parameter)) : new TakeCount(new ParameterRef(parameter));
        }
    }

    private static SlotId AddSlot(ProgramBuilder builder, List<(SlotId, StepSpec)> slots, StepSpec step, string delegateType, string text)
    {
        var id = new SlotId(slots.Count);
        builder.AddSlot(id, new TypeRef(delegateType), new TextFragment(text));
        slots.Add((id, step));
        return id;
    }

    private static Consumer ConsumerOf(ConsumerKind kind) => kind switch
    {
        ConsumerKind.Count => new ConsumeCount(),
        ConsumerKind.Any => new ConsumeAny(),
        ConsumerKind.First => new ConsumeFirst(false),
        _ => new ConsumeFirst(true),
    };

    /// <summary>Every chain of up to <paramref name="maxLength"/> steps over the pool of steps, for each consumer and source kind.</summary>
    public static IEnumerable<SiteSpec> All(int maxLength, params SourceKind[] sources)
    {
        var pool = new List<StepSpec>();
        for (var v = 0; v < Lambdas.PredicateText.Length; v++) pool.Add(new StepSpec(StepKind.Where, v));
        for (var v = 0; v < Lambdas.SelectorText.Length; v++) pool.Add(new StepSpec(StepKind.Select, v));
        for (var v = 0; v < Lambdas.CountValues.Length; v++) { pool.Add(new StepSpec(StepKind.Skip, v)); pool.Add(new StepSpec(StepKind.Take, v)); }
        foreach (var chain in Chains(pool, maxLength))
            foreach (var source in sources)
                foreach (var consumer in Enum.GetValues<ConsumerKind>())
                    yield return new SiteSpec(source, [.. chain], consumer);
    }

    private static IEnumerable<StepSpec[]> Chains(List<StepSpec> pool, int maxLength)
    {
        yield return [];
        var level = new List<StepSpec[]> { System.Array.Empty<StepSpec>() };
        for (var length = 1; length <= maxLength; length++)
        {
            level = level.SelectMany(prefix => pool.Select(step => prefix.Append(step).ToArray())).ToList();
            foreach (var chain in level) yield return chain;
        }
    }
}

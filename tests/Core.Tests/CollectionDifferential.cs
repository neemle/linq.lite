using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

// The differential of ToHashSet, ToDictionary and SequenceEqual (docs/design-stage-composition.md, 11.2): the plan is compiled by the rules and its program runs in the interpreter, the same call runs as real System.Linq with traced lambdas and a traced
// comparer (every Equals and GetHashCode of it), and the answer (the items of the set or the pairs of the dictionary in order, a boolean, or the kind of exception with its parameter name) and the whole trace must be equal.
internal sealed record CollectionSpec(StaticSource Source, string Shape, int Shift, string Case)
{
    public override string ToString() => $"{Source} {Shape}+{Shift} {Case}";

    public string Domain => Case is "HashSet-string" ? "string" : "int";

    public string Letters => Shape + (Domain != "int" ? "S" : "");

    public string TerminalName => Neemle.LinqLite.Core.Rules.Registry.TerminalName(Plan().Terminal);

    // A List static type can hold a subclass that reimplements the interface Count, and so can an opaque one.
    public Runtime[] Runtimes => [.. new PlanSpec(Source, "", 0, "Count", 0).Runtimes, .. Source is StaticSource.List or StaticSource.OpaqueEnumerable or StaticSource.OpaqueIList ? new[] { Runtime.DispatchList } : [], .. Source is StaticSource.UserSealedIList or StaticSource.OpaqueEnumerable or StaticSource.OpaqueIList ? new[] { Runtime.TracedList } : []];

    private static ElementType Of(string name) => new(name);

    public QueryPlan Plan()
    {
        var builder = PlanBuilder.From(new PlanSpec(Source, "", 0, "Count", 0).PlanSource);
        foreach (var c in Shape) _ = c == 'W' ? builder.Where() : builder.Select(Of("int"));
        if (Domain != "int") builder.Select(Of(Domain));
        return Case switch
        {
            "HashSet" => builder.ToHashSet(),
            "HashSet-c" => builder.ToHashSet(true),
            "HashSet-string" => builder.ToHashSet(),
            "Dict-k" => builder.ToDictionary(Of("int")),
            "Dict-ke" => builder.ToDictionary(Of("int"), Of("int")),
            "Dict-kc" => builder.ToDictionary(Of("int"), null, true),
            "Dict-kn" => builder.ToDictionary(Of("int")),
            "Dict-ken" => builder.ToDictionary(Of("int"), Of("int")),
            "Dict-kcn" => builder.ToDictionary(Of("int"), null, true),
            "Dict-kecn-string" => builder.ToDictionary(Of("string"), Of("int"), true),
            "Dict-kec-string" => builder.ToDictionary(Of("string"), Of("int"), true),
            _ => builder.ToDictionary(Of("string")),
        };
    }

    public Func<object?[], object?>[] Slots()
    {
        var all = new List<Func<object?[], object?>>();
        for (var i = 0; i < Shape.Length; i++)
        {
            var variant = (i + Shift) % 3;
            if (Shape[i] == 'W') { var f = Lambdas.Predicate(variant); all.Add(v => f((int)v[0]!)); }
            else { var f = Lambdas.Selector(variant); all.Add(v => f((int)v[0]!)); }
        }
        var terminal = Shift % 3;
        if (Domain == "string") all.Add(v => Text(terminal, (int)v[0]!));
        switch (Case)
        {
            case "Dict-kn":
                // A key that is a count of the calls: never a duplicate, so that the dictionary is built and its capacity is seen whatever the selectors in front make of the items.
                {
                    var calls = 0;
                    all.Add(v => calls++);
                    break;
                }
            case "Dict-ken": { var calls = 0; all.Add(v => calls++); all.Add(v => (int)v[0]! * 10); break; }
            case "Dict-kcn": { var calls = 0; all.Add(v => calls++); break; }
            case "Dict-kecn-string": { var calls = 0; all.Add(v => "k" + calls++); all.Add(v => (int)v[0]! + 100); break; }
            case "Dict-k" or "Dict-kc": all.Add(v => Key(terminal, (int)v[0]!)); break;
            case "Dict-ke": all.Add(v => Key(terminal, (int)v[0]!)); all.Add(v => (int)v[0]! * 10); break;
            case "Dict-kec-string": all.Add(v => Text(terminal, (int)v[0]!)); all.Add(v => (int)v[0]! + 100); break;
            case "Dict-k-string": all.Add(v => Text(terminal, (int)v[0]!)); break;
        }
        return [.. all];
    }

    // Keys that repeat for some variants (the duplicate-key exception) and are all different for another.
    private static int Key(int variant, int x) => variant switch { 0 => x % 3, 1 => x * 2, _ => x % 2 };

    private static string? Text(int variant, int x) => variant switch { 0 => x % 3 == 0 ? null : "k" + x % 4, 1 => "m" + x, _ => "z" + x % 2 };
}

internal static class CollectionDifferential
{
    public static readonly string[] Cases = ["HashSet", "HashSet-c", "HashSet-string", "Dict-k", "Dict-ke", "Dict-kc", "Dict-kec-string", "Dict-k-string", "Dict-kn", "Dict-ken", "Dict-kcn", "Dict-kecn-string"];

    public static readonly int[][] Data = [[], [3], [1, 2, 3, 4, 5, 6], [6, 5, 4, 3, 2, 1, 0], [4, 4, 2], [3, 3, 3], [7, 7, 7, 9, 8, 7], [2, 4, 6, 8], [1, 2, 3, 4, 5, 6, 7, 8, 9], [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11], [5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 6, 6, 6]];

    public static IEnumerable<CollectionSpec> All(params StaticSource[] sources)
    {
        foreach (var shape in new[] { "", "W", "S", "WW", "WS", "SW", "SS", "WWS", "SWS" })
            foreach (var shift in new[] { 0, 1, 2 })
                foreach (var source in sources)
                    foreach (var name in Cases)
                        yield return new CollectionSpec(source, shape, shift, name);
    }

    public static Differential.Outcome Linq(CollectionSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var slots = spec.Slots();
        T Call<T>(int slot, params object?[] arguments) => (T)RulesDifferential.Traced(trace, $"f{slot}({string.Join(",", arguments)})", slots[slot](arguments))!;
        var ints = RulesDifferential.Make(runtime, data, trace);
        for (var i = 0; i < spec.Shape.Length; i++)
        {
            var slot = i;
            ints = spec.Shape[i] == 'W' ? ints.Where(v => Call<bool>(slot, v)) : ints.Select(v => Call<int>(slot, v));
        }
        var t = spec.Shape.Length + (spec.Domain != "int" ? 1 : 0);
        IEnumerable<string?> strings() => ints.Select(v => Call<string?>(spec.Shape.Length, v));
        object? Run() => spec.Case switch
        {
            "HashSet" => ints.ToHashSet(),
            "HashSet-c" => ints.ToHashSet(new TracedEquality<int>(trace)),
            "HashSet-string" => strings().ToHashSet(),
            "Dict-k" or "Dict-kn" => ints.ToDictionary(x => Call<int>(t, x)),
            "Dict-ke" or "Dict-ken" => ints.ToDictionary(x => Call<int>(t, x), x => Call<int>(t + 1, x)),
            "Dict-kc" or "Dict-kcn" => ints.ToDictionary(x => Call<int>(t, x), new TracedEquality<int>(trace)),
            "Dict-kec-string" or "Dict-kecn-string" => ints.ToDictionary(x => Call<string>(t, x)!, x => Call<int>(t + 1, x), new TracedEquality<string>(trace)),
            _ => ints.ToDictionary(x => Call<string>(t, x)!),
        };
        return RulesDifferential.Answer(() => Describe(Run()), trace);
    }

    // The items in order and the capacity of the set or the dictionary: the capacity is what the presizing of the BCL leaves behind, and a program that sizes it otherwise is not the same query.
    internal static object? Describe(object? result) => result switch
    {
        HashSet<int> set => RulesDifferential.Text(set) + " capacity " + set.EnsureCapacity(0),
        HashSet<string?> set => RulesDifferential.Text(set) + " capacity " + set.EnsureCapacity(0),
        HashSet<object?> set => RulesDifferential.Text(set) + " capacity " + set.EnsureCapacity(0),
        Dictionary<int, int> dictionary => RulesDifferential.Text(dictionary) + " capacity " + dictionary.EnsureCapacity(0),
        Dictionary<string, int> dictionary => RulesDifferential.Text(dictionary) + " capacity " + dictionary.EnsureCapacity(0),
        Dictionary<object, object?> dictionary => RulesDifferential.Text(dictionary) + " capacity " + dictionary.EnsureCapacity(0),
        List<int> list => RulesDifferential.Text(list) + " capacity " + list.Capacity,
        _ => result,
    };

    public static Differential.Outcome Interpreted(Program program, CollectionSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var slots = spec.Slots();
        var arguments = new List<object?> { RulesDifferential.Make(runtime, data, trace) };
        switch (spec.Case)
        {
            case "HashSet-c" or "Dict-kc" or "Dict-kcn": arguments.Add(new TracedEquality<int>(trace)); break;
            case "Dict-kec-string" or "Dict-kecn-string": arguments.Add(new TracedEquality<string>(trace)); break;
        }
        object? Slot(SlotId id, object?[] values) => RulesDifferential.Traced(trace, $"f{id.Value}({string.Join(",", values)})", slots[id.Value](values));
        return RulesDifferential.Answer(() => Describe(new Interpreter(program, [.. arguments], Slot).Run()), trace);
    }

    public static Program? Compile(CollectionSpec spec) => SiteCompiler.Compile(spec.Plan()) is Compiled compiled ? compiled.Program : null;

    public static List<string> Mismatches(IEnumerable<CollectionSpec> specs, out int compiled, out int declined, int limit = 10)
    {
        var found = new List<string>();
        var count = 0;
        (compiled, declined) = (0, 0);
        foreach (var spec in specs)
        {
            var program = Compile(spec);
            if (program == null) { declined++; continue; }
            compiled++;
            foreach (var runtime in spec.Runtimes)
                foreach (var data in Data.Where(d => RulesDifferential.Applicable(runtime, d)))
                {
                    var expected = Linq(spec, runtime, data);
                    var actual = Interpreted(program, spec, runtime, data);
                    if (expected == actual) continue;
                    count++;
                    if (found.Count < limit) found.Add($"{spec} {runtime} over [{string.Join(",", data)}]: linq {expected} / program {actual}");
                }
        }
        if (count > found.Count) found.Add($"... {count} differences in all");
        return found;
    }
}

// SequenceEqual on a source itself: the first sequence is of every run-time class the static type allows, the second of every kind a call can pass (an array, a List, a read-only list, a traced sequence, null), with the comparer or without; the answer and the
// whole trace (the enumerators of both sequences, every comparison) must equal System.Linq's.
internal sealed record SequenceSpec(StaticSource Source, string Second, bool Comparer, int Variant)
{
    public override string ToString() => $"{Source} second {Second}{(Comparer ? " comparer" : "")} variant {Variant}";

    public Runtime[] Runtimes => [.. new PlanSpec(Source, "", 0, "Count", 0).Runtimes, .. Source is StaticSource.List or StaticSource.OpaqueEnumerable or StaticSource.OpaqueIList ? new[] { Runtime.DispatchList } : []];

    public QueryPlan Plan() => PlanBuilder.From(new PlanSpec(Source, "", 0, "Count", 0).PlanSource).SequenceEqual(Comparer);

    public static readonly string[] Seconds = ["array", "list", "readonly", "sequence", "null"];

    // What the second sequence holds for a first one of these items: the same, one item more, one item less, one item changed, reversed.
    public static int[] SecondData(int variant, int[] data) => variant switch
    {
        0 => data,
        1 => [.. data, 9],
        2 => data.Length == 0 ? data : data[..^1],
        3 => data.Length == 0 ? [1] : [data[0] + 1, .. data[1..]],
        _ => [.. data.Reverse()],
    };
}

internal static class SequenceDifferential
{
    public static IEnumerable<SequenceSpec> All(params StaticSource[] sources)
    {
        foreach (var source in sources)
            foreach (var second in SequenceSpec.Seconds)
                foreach (var comparer in new[] { false, true })
                    foreach (var variant in Enumerable.Range(0, 5))
                        yield return new SequenceSpec(source, second, comparer, variant);
    }

    private static IEnumerable<int>? Second(SequenceSpec spec, int[] data, List<string> trace)
    {
        var items = SequenceSpec.SecondData(spec.Variant, data);
        return spec.Second switch
        {
            "array" => items,
            "list" => new List<int>(items),
            "readonly" => new System.Collections.ObjectModel.ReadOnlyCollection<int>(items),
            "sequence" => new TracedSource(items, trace),
            _ => null,
        };
    }

    public static Differential.Outcome Linq(SequenceSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var first = RulesDifferential.Make(runtime, data, trace);
        var second = Second(spec, data, trace)!;
        return RulesDifferential.Answer(() => spec.Comparer ? first.SequenceEqual(second, new TracedEquality<int>(trace)) : first.SequenceEqual(second), trace);
    }

    public static Differential.Outcome Interpreted(Program program, SequenceSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var arguments = new List<object?> { RulesDifferential.Make(runtime, data, trace), Second(spec, data, trace) };
        if (spec.Comparer) arguments.Add(new TracedEquality<int>(trace));
        return RulesDifferential.Answer(() => new Interpreter(program, [.. arguments], (_, _) => throw new InvalidOperationException("no slots")).Run(), trace);
    }

    public static List<string> Mismatches(IEnumerable<SequenceSpec> specs, out int compiled, int limit = 10)
    {
        var found = new List<string>();
        var count = 0;
        compiled = 0;
        foreach (var spec in specs)
        {
            if (SiteCompiler.Compile(spec.Plan()) is not Compiled outcome) continue;
            compiled++;
            foreach (var runtime in spec.Runtimes)
                foreach (var data in CollectionDifferential.Data.Where(d => RulesDifferential.Applicable(runtime, d)))
                {
                    var expected = Linq(spec, runtime, data);
                    var actual = Interpreted(outcome.Program, spec, runtime, data);
                    if (expected == actual) continue;
                    count++;
                    if (found.Count < limit) found.Add($"{spec} {runtime} over [{string.Join(",", data)}]: linq {expected} / program {actual}");
                }
        }
        if (count > found.Count) found.Add($"... {count} differences in all");
        return found;
    }
}

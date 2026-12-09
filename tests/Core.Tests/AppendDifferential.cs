using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

// The differential of Append and Prepend (docs/design-stage-composition.md, 11.2): chains of Where, Select, Append, Prepend, DefaultIfEmpty() and DefaultIfEmpty(value) (every shape up to three steps) end in a terminal that reads the AppendPrepend iterator through its enumerator; the plan is compiled
// by the rules and its program runs in the interpreter, the same chain runs as real System.Linq with traced lambdas, and the answer and the whole trace (every lambda call and every enumerator event of a sequence source) must be equal. The terminals the iterator
// answers by its own overrides are declined with the BCL file, and the test says so.
internal sealed record AppendSpec(StaticSource Source, string Shape, int Shift, string Case)
{
    public override string ToString() => $"{Source} {Shape}+{Shift} {Case}";

    public Runtime[] Runtimes => [.. new PlanSpec(Source, "", 0, "Count", 0).Runtimes, .. Source is StaticSource.List or StaticSource.OpaqueEnumerable or StaticSource.OpaqueIList ? new[] { Runtime.DispatchList } : [], .. Source is StaticSource.UserSealedIList or StaticSource.OpaqueEnumerable or StaticSource.OpaqueIList ? new[] { Runtime.TracedList } : []];

    public string TerminalName => Neemle.LinqLite.Core.Rules.Registry.TerminalName(Plan().Terminal);

    private static ElementType Int => new("int");

    public QueryPlan Plan()
    {
        var builder = PlanBuilder.From(new PlanSpec(Source, "", 0, "Count", 0).PlanSource);
        foreach (var c in Shape)
            _ = c switch { 'W' => builder.Where(), 'S' => builder.Select(Int), 'A' => builder.Append(), 'P' => builder.Prepend(), 'D' => builder.DefaultIfEmpty(), _ => builder.DefaultIfEmpty(true) };
        return Case switch
        {
            "Count(p)" => builder.Count(true),
            "LongCount" => builder.Count(false, null, true),
            "LongCount(p)" => builder.Count(true, null, true),
            "Any(p)" => builder.Any(true),
            "All(p)" => builder.All(),
            "First(p)" => builder.First(false, true),
            "Last(p)" => builder.Last(false, true),
            "Single(p)" => builder.Single(false, true),
            "Sum" => builder.Sum("int", false, false),
            "Aggregate-f" => builder.Aggregate(),
            "ToHashSet" => builder.ToHashSet(),
            "MinBy-k" => builder.ExtremeBy(false, Int, false, false),
            "FirstOrDefault" => builder.First(true),
            "LastOrDefault" => builder.Last(true),
            "ElementAt" or "ElementAt0" or "ElementAt9" or "ElementAt-1" => builder.ElementAt(),
            "ElementAtOrDefault9" => builder.ElementAt(true),
            "Contains" or "Contains100" or "Contains101" or "Contains102" => builder.Contains(),
            "Count" => builder.Count(),
            "Any" => builder.Any(),
            "First" => builder.First(),
            "Last" => builder.Last(),
            "ToArray" => builder.ToArray(),
            "Dict-kn" => builder.ToDictionary(Int),
            _ => builder.ToList(),
        };
    }

    /// <summary>The plan is expected to be declined (the BCL answer depends on a class the rules cannot ask).</summary>
    public bool Declined => false;

    public object? Argument => Case switch { "ElementAt" => 1, "ElementAt0" => 0, "ElementAt9" or "ElementAtOrDefault9" => 9, "ElementAt-1" => -1, "Contains" => 5, "Contains100" => 100, "Contains101" => 101, "Contains102" => 102, _ => null };

    /// <summary>The value an Append or a Prepend passes: 100 plus the place of the operator, so that every one is different.</summary>
    public static int ValueOf(int place) => 100 + place;

    public Func<object?[], object?>[] Slots()
    {
        var all = new List<Func<object?[], object?>>();
        for (var i = 0; i < Shape.Length; i++)
        {
            var variant = (i + Shift) % 3;
            if (Shape[i] == 'W') { var f = Lambdas.Predicate(variant); all.Add(v => f((int)v[0]!)); }
            else if (Shape[i] == 'S') { var f = Lambdas.Selector(variant); all.Add(v => f((int)v[0]!)); }
        }
        var terminal = Shift % 3;
        switch (Case)
        {
            case "MinBy-k": all.Add(v => Lambdas.Selector(terminal)((int)v[0]!) % 4); break;
            case "Aggregate-f": all.Add(v => unchecked((int)v[0]! * 3 + (int)v[1]!)); break;
            // A key that is a count of the calls: never a duplicate, so that the dictionary is built and its capacity is seen.
            case "Dict-kn": { var calls = 0; all.Add(v => calls++); break; }
            case "Count(p)" or "LongCount(p)" or "Any(p)" or "All(p)" or "First(p)" or "Last(p)" or "Single(p)": { var f = Lambdas.Predicate(terminal); all.Add(v => f((int)v[0]!)); break; }
        }
        return [.. all];
    }
}

internal static class AppendDifferential
{
    public static readonly string[] Cases = ["Count(p)", "LongCount", "LongCount(p)", "Any(p)", "All(p)", "First(p)", "Last(p)", "Single(p)", "Sum", "Aggregate-f", "ToHashSet", "MinBy-k", "Count", "Any", "First", "Last", "FirstOrDefault", "LastOrDefault", "ElementAt", "ElementAt0", "ElementAt9", "ElementAt-1", "ElementAtOrDefault9", "Contains", "Contains100", "Contains101", "Contains102", "ToArray", "ToList", "Dict-kn"];

    public static readonly int[][] Data = [[], [3], [1, 2, 3, 4, 5, 6], [6, 5, 4, 3, 2, 1, 0], [4, 4, 2], [2, 4, 6, 8]];

    public static IEnumerable<string> Shapes()
    {
        var level = new List<string> { "" };
        for (var i = 0; i < 3; i++)
        {
            level = [.. level.SelectMany(prefix => new[] { prefix + "W", prefix + "S", prefix + "A", prefix + "P", prefix + "D", prefix + "E" })];
            foreach (var shape in level) if (shape.Any(c => c is 'A' or 'P' or 'D' or 'E')) yield return shape;
        }
    }

    public static IEnumerable<AppendSpec> All(params StaticSource[] sources)
    {
        foreach (var shape in Shapes())
            foreach (var shift in new[] { 0, 1 })
                foreach (var source in sources)
                    foreach (var name in Cases)
                        yield return new AppendSpec(source, shape, shift, name);
    }

    private static object? Terminal(AppendSpec spec, IEnumerable<int> chain, Func<int, object?[], object?> call)
    {
        var t = spec.Shape.Count(c => c is 'W' or 'S');
        bool P(int x) => (bool)call(t, [x])!;
        return spec.Case switch
        {
            "Count(p)" => chain.Count(P),
            "LongCount" => chain.LongCount(),
            "LongCount(p)" => chain.LongCount(P),
            "Any(p)" => chain.Any(P),
            "All(p)" => chain.All(P),
            "First(p)" => chain.First(P),
            "Last(p)" => chain.Last(P),
            "Single(p)" => chain.Single(P),
            "Sum" => chain.Sum(),
            "Aggregate-f" => chain.Aggregate((a, x) => (int)call(t, [a, x])!),
            "ToHashSet" => chain.ToHashSet(),
            "MinBy-k" => chain.MinBy(x => (int)call(t, [x])!),
            "Count" => chain.Count(),
            "Any" => chain.Any(),
            "First" => chain.First(),
            "Last" => chain.Last(),
            "FirstOrDefault" => chain.FirstOrDefault(),
            "LastOrDefault" => chain.LastOrDefault(),
            "ElementAt" or "ElementAt0" or "ElementAt9" or "ElementAt-1" => chain.ElementAt((int)spec.Argument!),
            "ElementAtOrDefault9" => chain.ElementAtOrDefault(9),
            "Contains" or "Contains100" or "Contains101" or "Contains102" => chain.Contains((int)spec.Argument!),
            "ToArray" => chain.ToArray(),
            "Dict-kn" => chain.ToDictionary(x => (int)call(t, [x])!),
            _ => chain.ToList(),
        };
    }

    public static Differential.Outcome Linq(AppendSpec spec, Runtime runtime, int[] data,
        Func<int[], List<string>, IEnumerable<int>>? source = null)
    {
        var trace = new List<string>();
        var slots = spec.Slots();
        object? Call(int slot, object?[] arguments) => RulesDifferential.Traced(trace, $"f{slot}({string.Join(",", arguments)})", slots[slot](arguments));
        var chain = source?.Invoke(data, trace) ?? RulesDifferential.Make(runtime, data, trace);
        var place = 0;
        for (var i = 0; i < spec.Shape.Length; i++)
        {
            var slot = place;
            switch (spec.Shape[i])
            {
                case 'W': chain = chain.Where(v => (bool)Call(slot, [v])!); place++; break;
                case 'S': chain = chain.Select(v => (int)Call(slot, [v])!); place++; break;
                case 'A': chain = chain.Append(AppendSpec.ValueOf(i)); break;
                case 'P': chain = chain.Prepend(AppendSpec.ValueOf(i)); break;
                case 'D': chain = chain.DefaultIfEmpty(); break;
                default: chain = chain.DefaultIfEmpty(AppendSpec.ValueOf(i)); break;
            }
        }
        return RulesDifferential.Answer(() => RulesDifferential.Text(CollectionDifferential.Describe(Terminal(spec, chain, Call))), trace);
    }

    public static Differential.Outcome Interpreted(Program program, AppendSpec spec, Runtime runtime, int[] data,
        Func<int[], List<string>, IEnumerable<int>>? source = null)
    {
        var trace = new List<string>();
        var slots = spec.Slots();
        var read = source?.Invoke(data, trace) ?? RulesDifferential.Make(runtime, data, trace);
        var arguments = new List<object?> { read };
        for (var i = 0; i < spec.Shape.Length; i++)
            if (spec.Shape[i] is 'A' or 'P' or 'E') arguments.Add(AppendSpec.ValueOf(i));
        if (spec.Argument != null) arguments.Add(spec.Argument);
        object? Slot(SlotId id, object?[] values) => RulesDifferential.Traced(trace, $"f{id.Value}({string.Join(",", values)})", slots[id.Value](values));
        return RulesDifferential.Answer(() => RulesDifferential.Text(CollectionDifferential.Describe(new Interpreter(program, [.. arguments], Slot).Run())), trace);
    }

    public static List<string> Mismatches(IEnumerable<AppendSpec> specs, out int compiled, out int declined, int limit = 10)
    {
        var found = new List<string>();
        var count = 0;
        (compiled, declined) = (0, 0);
        foreach (var spec in specs)
        {
            SiteOutcome made;
            try { made = SiteCompiler.Compile(spec.Plan()); }
            catch (Exception exception) { throw new InvalidOperationException(spec + ": " + exception.GetType().Name + " " + exception.Message + " at " + exception.StackTrace?.Split('\n').FirstOrDefault(), exception); }
            if (made is not Compiled outcome) { declined++; continue; }
            compiled++;
            foreach (var runtime in spec.Runtimes)
                foreach (var data in Data.Where(d => RulesDifferential.Applicable(runtime, d)))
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

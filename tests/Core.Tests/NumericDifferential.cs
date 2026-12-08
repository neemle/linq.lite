using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

// The differential of Sum, Average, Min and Max (docs/design-stage-composition.md, 11.2) over the five numeric types: the plan is compiled by the rules and its program runs in the interpreter, the same chain runs as real System.Linq with traced lambdas, and the
// answer (a value, or the kind of exception), the exact bits of a float or a double, and the whole trace must be equal. The plain overloads over IEnumerable<T> are reached for a type other than int through a last Select to that type, so the chain is the one
// the front reads (`Select(f).Sum()`); the selector overloads take the typed lambda as the terminal's own.
internal sealed record NumericSpec(StaticSource Source, string Shape, int Shift, string Op, string Kind, bool Selector, bool Nullable = false)
{
    public override string ToString() => $"{Source} {Shape}+{Shift} {Op}<{Kind}{(Nullable ? "?" : "")}>{(Selector ? "(f)" : "")}";

    /// <summary>The operators of the plan: the shape, then the Select to the type that a plain overload over another type than int needs.</summary>
    public string Operators => Shape + (!Selector && (Kind != "int" || Nullable) ? "S" : "");

    public string TerminalName => Op + (Nullable ? "?" : "") + (Selector ? "(f)" : "");

    public Runtime[] Runtimes => new PlanSpec(Source, "", 0, "Count", 0).Runtimes;

    /// <summary>The lambda of each slot in plan order: a predicate or an int selector from the shape, then the typed selectors.</summary>
    public (string Type, int Variant)[] Lambdas
    {
        get
        {
            var all = new List<string>();
            for (var i = 0; i < Operators.Length; i++) all.Add(Operators[i] == 'W' ? "bool" : (i == Shape.Length ? Kind + (Nullable ? "?" : "") : "int"));
            if (Selector) all.Add(Kind + (Nullable ? "?" : ""));
            return [.. all.Select((type, i) => (type, (i + Shift) % 3))];
        }
    }

    public QueryPlan Plan()
    {
        var source = new PlanSpec(Source, "", 0, "Count", 0).PlanSource;
        var builder = PlanBuilder.From(source);
        for (var i = 0; i < Operators.Length; i++) _ = Operators[i] == 'W' ? builder.Where() : builder.Select(new ElementType(i == Shape.Length ? Kind + (Nullable ? "?" : "") : "int"));
        return Op switch
        {
            "Sum" => builder.Sum(Kind, Selector, Nullable),
            "Average" => builder.Average(Kind, Selector, Nullable),
            "Min" => builder.Min(Kind, Selector, Nullable),
            _ => builder.Max(Kind, Selector, Nullable),
        };
    }
}

internal static class NumericDifferential
{
    public static readonly string[] Kinds = ["int", "long", "float", "double", "decimal"];
    public static readonly string[] Ops = ["Sum", "Average", "Min", "Max"];

    // The values include the ones that overflow a sum, and the lambdas the ones that give NaN, the largest value of a type and an infinity.
    public static readonly int[][] Data = [[], [3], [1, 2, 3, 4, 5, 6], [6, 5, 4, 3, 2, 1, 0], [4, 4, 2], [int.MaxValue, 1, 5], [int.MinValue, -1, 7], [7, 7, 7, 9, 8, 7], [3, 3, 3], [2, 4, 6, 8]];

    public static IEnumerable<NumericSpec> All(params StaticSource[] sources)
    {
        foreach (var shape in new[] { "", "W", "S", "WW", "WS", "SW", "SS", "WWW", "WWS", "WSW", "WSS", "SWW", "SWS", "SSW", "SSS" })
            foreach (var shift in new[] { 0, 1 })
                foreach (var source in sources)
                    foreach (var op in Ops)
                        foreach (var kind in Kinds)
                            foreach (var selector in new[] { false, true })
                                foreach (var nullable in new[] { false, true })
                                    yield return new NumericSpec(source, shape, shift, op, kind, selector, nullable);
    }

    private static object Typed(string kind, int variant, int x) => kind switch
    {
        "int" => variant switch { 0 => x, 1 => unchecked(x + 1), _ => x % 3 },
        "long" => variant switch { 0 => (long)x, 1 => unchecked((long)x * 3000000000L), _ => long.MaxValue - Math.Abs((long)x) },
        "float" => variant switch { 0 => x * 0.5f, 1 => x == 3 ? float.NaN : x, _ => x % 2 == 0 ? float.MaxValue : -x },
        "double" => variant switch { 0 => x * 0.5, 1 => x % 3 == 0 ? double.NaN : x, _ => x % 2 == 0 ? double.MaxValue : -x },
        _ => variant switch { 0 => x * 0.5m, 1 => x % 2 == 0 ? decimal.MaxValue : x, _ => (decimal)x },
    };

    // The nullable forms: a lambda that has no value for some items (variant 0 for 3, variant 1 for the even ones), so that an all-null sequence, leading nulls and nulls in the middle all occur.
    private static object? TypedOrNull(NumericSpec spec, int variant, int x) => spec.Nullable && (variant == 0 && x == 3 || variant == 1 && x % 2 == 0) ? null : Typed(spec.Kind, variant, x);

    public static Differential.Outcome Linq(NumericSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var chain = RulesDifferential.Make(runtime, data, trace);
        var lambdas = spec.Lambdas;
        for (var i = 0; i < spec.Operators.Length; i++)
        {
            var (type, variant) = lambdas[i];
            if (type == "bool") { var f = Lambdas.Predicate(variant); chain = chain.Where(v => RulesDifferential.Traced(trace, $"w{variant}({v})", f(v))); }
            else if (i < spec.Shape.Length) { var f = Lambdas.Selector(variant); chain = chain.Select(v => RulesDifferential.Traced(trace, $"s{variant}({v})", f(v))); }
            else return RulesDifferential.Answer(() => Plain(spec, chain, variant, trace), trace);
        }
        if (!spec.Selector) return RulesDifferential.Answer(() => Plain(spec, chain, 0, trace), trace);
        return RulesDifferential.Answer(() => WithSelector(spec, chain, lambdas[^1].Variant, trace), trace);
    }

    // The plain overload over IEnumerable<int> (a chain of ints), or over the type the last Select gives.
    private static object? Plain(NumericSpec spec, IEnumerable<int> chain, int variant, List<string> trace)
    {
        T Traced<T>(int x, string name) => (T)RulesDifferential.Traced(trace, $"{name}{variant}({x})", TypedOrNull(spec, variant, x))!;
        if (spec.Nullable) return PlainNullable(spec, chain, variant, trace);
        switch (spec.Kind)
        {
            case "int": return spec.Op switch { "Sum" => (object)chain.Sum(), "Average" => chain.Average(), "Min" => chain.Min(), _ => chain.Max() };
            case "long": { var t = chain.Select(x => Traced<long>(x, "t")); return spec.Op switch { "Sum" => (object)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
            case "float": { var t = chain.Select(x => Traced<float>(x, "t")); return spec.Op switch { "Sum" => (object)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
            case "double": { var t = chain.Select(x => Traced<double>(x, "t")); return spec.Op switch { "Sum" => (object)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
            default: { var t = chain.Select(x => Traced<decimal>(x, "t")); return spec.Op switch { "Sum" => (object)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
        }
    }

    private static object? WithSelector(NumericSpec spec, IEnumerable<int> chain, int variant, List<string> trace)
    {
        T Traced<T>(int x) => (T)RulesDifferential.Traced(trace, $"t{variant}({x})", TypedOrNull(spec, variant, x))!;
        if (spec.Nullable) return WithSelectorNullable(spec, chain, variant, trace);
        switch (spec.Kind)
        {
            case "int": { Func<int, int> f = x => Traced<int>(x); return spec.Op switch { "Sum" => (object)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            case "long": { Func<int, long> f = x => Traced<long>(x); return spec.Op switch { "Sum" => (object)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            case "float": { Func<int, float> f = x => Traced<float>(x); return spec.Op switch { "Sum" => (object)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            case "double": { Func<int, double> f = x => Traced<double>(x); return spec.Op switch { "Sum" => (object)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            default: { Func<int, decimal> f = x => Traced<decimal>(x); return spec.Op switch { "Sum" => (object)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
        }
    }

    private static object? PlainNullable(NumericSpec spec, IEnumerable<int> chain, int variant, List<string> trace)
    {
        T? Traced<T>(int x) where T : struct => (T?)RulesDifferential.Traced(trace, $"t{variant}({x})", TypedOrNull(spec, variant, x));
        switch (spec.Kind)
        {
            case "int": { var t = chain.Select(x => Traced<int>(x)); return spec.Op switch { "Sum" => (object?)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
            case "long": { var t = chain.Select(x => Traced<long>(x)); return spec.Op switch { "Sum" => (object?)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
            case "float": { var t = chain.Select(x => Traced<float>(x)); return spec.Op switch { "Sum" => (object?)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
            case "double": { var t = chain.Select(x => Traced<double>(x)); return spec.Op switch { "Sum" => (object?)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
            default: { var t = chain.Select(x => Traced<decimal>(x)); return spec.Op switch { "Sum" => (object?)t.Sum(), "Average" => t.Average(), "Min" => t.Min(), _ => t.Max() }; }
        }
    }

    private static object? WithSelectorNullable(NumericSpec spec, IEnumerable<int> chain, int variant, List<string> trace)
    {
        T? Traced<T>(int x) where T : struct => (T?)RulesDifferential.Traced(trace, $"t{variant}({x})", TypedOrNull(spec, variant, x));
        switch (spec.Kind)
        {
            case "int": { Func<int, int?> f = x => Traced<int>(x); return spec.Op switch { "Sum" => (object?)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            case "long": { Func<int, long?> f = x => Traced<long>(x); return spec.Op switch { "Sum" => (object?)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            case "float": { Func<int, float?> f = x => Traced<float>(x); return spec.Op switch { "Sum" => (object?)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            case "double": { Func<int, double?> f = x => Traced<double>(x); return spec.Op switch { "Sum" => (object?)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
            default: { Func<int, decimal?> f = x => Traced<decimal>(x); return spec.Op switch { "Sum" => (object?)chain.Sum(f), "Average" => chain.Average(f), "Min" => chain.Min(f), _ => chain.Max(f) }; }
        }
    }

    public static Differential.Outcome Interpreted(Program program, NumericSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var lambdas = spec.Lambdas;
        object? Slot(SlotId id, object?[] values)
        {
            var (type, variant) = lambdas[id.Value];
            var value = (int)values[0]!;
            if (type == "bool") return RulesDifferential.Traced(trace, $"w{variant}({value})", Lambdas.Predicate(variant)(value));
            if (type == "int" && id.Value < spec.Shape.Length) return RulesDifferential.Traced(trace, $"s{variant}({value})", Lambdas.Selector(variant)(value));
            // The last Select to the type of a plain overload is named `t` in the BCL side's trace as well.
            return RulesDifferential.Traced(trace, $"t{variant}({value})", TypedOrNull(spec, variant, value));
        }
        return RulesDifferential.Answer(() => new Interpreter(program, [RulesDifferential.Make(runtime, data, trace)], Slot).Run(), trace);
    }

    public static Program? Compile(NumericSpec spec) => SiteCompiler.Compile(spec.Plan()) is Compiled compiled ? compiled.Program : null;

    public static List<string> Mismatches(IEnumerable<NumericSpec> specs, out int compiled, out int declined, int limit = 10)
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

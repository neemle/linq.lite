using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

// The differential of Min and Max of a generic type, MinBy, MaxBy and Aggregate (docs/design-stage-composition.md, 11.2): the plan is compiled by the rules and its program runs in the interpreter, the same chain runs as real System.Linq with traced lambdas
// and a traced comparer, and the answer (a value, or the kind of exception) and the whole trace (every lambda call, every comparison, and for a sequence source every enumerator event) must be equal. The element types cover what the BCL branches on:
// a value type (int, char), a reference type with nulls (string) and a nullable value type (int?).

/// <summary>A comparer the interpreter can call without knowing the type argument: the test-side stand-in of an `IComparer&lt;T&gt;` value.</summary>
internal interface IBoxedComparer
{
    int CompareBoxed(object? left, object? right);
}

internal sealed class TracedComparer<T>(List<string> trace) : IComparer<T>, IBoxedComparer
{
    public int Compare(T? left, T? right)
    {
        trace.Add($"c({left},{right})");
        return Comparer<T>.Default.Compare(left, right);
    }

    public int CompareBoxed(object? left, object? right) => Compare((T?)left, (T?)right);
}

/// <summary>`Comparer&lt;T&gt;.Default` as the interpreter has it: untraced, as the real one is.</summary>
internal sealed class DefaultBoxedComparer : IBoxedComparer
{
    public static readonly DefaultBoxedComparer Instance = new();

    public int CompareBoxed(object? left, object? right) => System.Collections.Comparer.Default.Compare(left, right);
}

internal sealed record GenericSpec(StaticSource Source, string Shape, int Shift, string Case)
{
    public override string ToString() => $"{Source} {Shape}+{Shift} {Case}";

    /// <summary>The type the chain delivers to the terminal; a Select to it ends the operators when it is not int.</summary>
    public string Domain => Case switch
    {
        "MinC-nint" or "MinBy-nint-int" => "int?",
        "MaxC-string" or "Min-string" or "Max-string" or "MaxByC-string-int" or "Aggregate-string" => "string",
        _ => "int",
    };

    public int Operators => Shape.Length + (Domain != "int" ? 1 : 0);

    /// <summary>The operators as the registry's letters: the shape and the Select to the domain.</summary>
    public string Letters => Shape + (Domain != "int" ? "S" : "");

    public string TerminalName => Neemle.LinqLite.Core.Rules.Registry.TerminalName(Plan().Terminal);

    public Runtime[] Runtimes => new PlanSpec(Source, "", 0, "Count", 0).Runtimes;

    private static ElementType Of(string name) => new(name);

    public QueryPlan Plan()
    {
        var builder = PlanBuilder.From(new PlanSpec(Source, "", 0, "Count", 0).PlanSource);
        foreach (var c in Shape) _ = c == 'W' ? builder.Where() : builder.Select(Of("int"));
        if (Domain != "int") builder.Select(Of(Domain));
        return Case switch
        {
            "MinC-int" => builder.Extreme(false, Of("int"), false, withComparer: true),
            "MinC-nint" => builder.Extreme(false, Of("int?"), true, withComparer: true),
            "MaxC-string" => builder.Extreme(true, Of("string"), true, withComparer: true),
            "Min-string" => builder.Extreme(false, Of("string"), true),
            "Max-string" => builder.Extreme(true, Of("string"), true),
            "MinF-char" => builder.Extreme(false, Of("char"), false, withSelector: true),
            "MaxF-string" => builder.Extreme(true, Of("string"), true, withSelector: true),
            "MinBy-int-int" => builder.ExtremeBy(false, Of("int"), false, false),
            "MaxBy-int-int" => builder.ExtremeBy(true, Of("int"), false, false),
            "MinByC-int-int" => builder.ExtremeBy(false, Of("int"), false, false, withComparer: true),
            "MaxBy-int-string" => builder.ExtremeBy(true, Of("string"), true, false),
            "MinBy-int-nint" => builder.ExtremeBy(false, Of("int?"), true, false),
            "MaxByC-string-int" => builder.ExtremeBy(true, Of("int"), false, true, withComparer: true),
            "MinBy-nint-int" => builder.ExtremeBy(false, Of("int"), false, true),
            "Aggregate-f" => builder.Aggregate(),
            "Aggregate-sf" => builder.Aggregate(Of("int")),
            "Aggregate-sfr" => builder.Aggregate(Of("string"), Of("int")),
            _ => builder.Aggregate(),
        };
    }

    /// <summary>The functions of the slots in plan order: the operators of the shape, the Select to the domain, then the lambdas of the terminal.</summary>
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
        if (Domain == "int?") all.Add(v => Nullable(terminal, (int)v[0]!));
        switch (Case)
        {
            case "MinF-char": all.Add(v => (char)('a' + Math.Abs((int)v[0]! * (terminal + 1)) % 5)); break;
            case "MaxF-string": all.Add(v => Text(terminal + 1, (int)v[0]!)); break;
            case "MinBy-int-int" or "MaxBy-int-int" or "MinByC-int-int": all.Add(v => Key(terminal, (int)v[0]!)); break;
            case "MaxBy-int-string": all.Add(v => Text(terminal + 1, (int)v[0]!)); break;
            case "MinBy-int-nint": all.Add(v => Nullable(terminal + 1, (int)v[0]!)); break;
            case "MaxByC-string-int": all.Add(v => v[0] is string s ? s.Length : -1); break;
            case "MinBy-nint-int": all.Add(v => v[0] is int n ? Key(terminal, n) : -5); break;
            case "Aggregate-f": all.Add(v => unchecked((int)v[0]! * 3 + (int)v[1]!)); break;
            case "Aggregate-sf": all.Add(v => unchecked((int)v[0]! * 5 - (int)v[1]!)); break;
            case "Aggregate-sfr": all.Add(v => (string)v[0]! + (int)v[1]!); all.Add(v => ((string)v[0]!).Length); break;
            case "Aggregate-string": all.Add(v => (string?)v[0] + (string?)v[1]); break;
        }
        return [.. all];
    }

    private static int Key(int variant, int x) => variant switch { 0 => x % 3, 1 => -x, _ => x % 2 };

    // Strings with nulls and repeated values: so that a null leads, trails and sits between others, and equal keys occur.
    private static string? Text(int variant, int x) => (variant % 3) switch { 0 => x % 3 == 0 ? null : "k" + x % 4, 1 => x % 2 == 0 ? "m" + x % 3 : null, _ => "z" + (10 - x) % 5 };

    private static int? Nullable(int variant, int x) => (variant % 3) switch { 0 => x % 3 == 0 ? null : x % 4, 1 => x % 2 == 0 ? x : null, _ => x % 2 == 0 ? null : -x };
}

internal static class GenericDifferential
{
    public static readonly string[] Cases =
    [
        "MinC-int", "MinC-nint", "MaxC-string", "Min-string", "Max-string", "MinF-char", "MaxF-string",
        "MinBy-int-int", "MaxBy-int-int", "MinByC-int-int", "MaxBy-int-string", "MinBy-int-nint", "MaxByC-string-int", "MinBy-nint-int",
        "Aggregate-f", "Aggregate-sf", "Aggregate-sfr", "Aggregate-string",
    ];

    public static readonly int[][] Data = [[], [3], [1, 2, 3, 4, 5, 6], [6, 5, 4, 3, 2, 1, 0], [4, 4, 2], [3, 3, 3], [7, 7, 7, 9, 8, 7], [2, 4, 6, 8], [int.MinValue, -1, 7]];

    public static IEnumerable<GenericSpec> All(params StaticSource[] sources)
    {
        foreach (var shape in new[] { "", "W", "S", "WW", "WS", "SW", "SS", "WWS", "SWS" })
            foreach (var shift in new[] { 0, 1, 2 })
                foreach (var source in sources)
                    foreach (var name in Cases)
                        yield return new GenericSpec(source, shape, shift, name);
    }

    public static Differential.Outcome Linq(GenericSpec spec, Runtime runtime, int[] data)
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
        var t = spec.Operators;
        IEnumerable<string?> strings() => ints.Select(v => Call<string?>(spec.Shape.Length, v));
        IEnumerable<int?> nullables() => ints.Select(v => Call<int?>(spec.Shape.Length, v));
        object? Run() => spec.Case switch
        {
            "MinC-int" => ints.Min(new TracedComparer<int>(trace)),
            "MinC-nint" => nullables().Min(new TracedComparer<int?>(trace)),
            "MaxC-string" => strings().Max(new TracedComparer<string?>(trace)),
            "Min-string" => strings().Min(),
            "Max-string" => strings().Max(),
            "MinF-char" => ints.Min(x => Call<char>(t, x)),
            "MaxF-string" => ints.Max(x => Call<string?>(t, x)),
            "MinBy-int-int" => ints.MinBy(x => Call<int>(t, x)),
            "MaxBy-int-int" => ints.MaxBy(x => Call<int>(t, x)),
            "MinByC-int-int" => ints.MinBy(x => Call<int>(t, x), new TracedComparer<int>(trace)),
            "MaxBy-int-string" => ints.MaxBy(x => Call<string?>(t, x)),
            "MinBy-int-nint" => ints.MinBy(x => Call<int?>(t, x)),
            "MaxByC-string-int" => strings().MaxBy(x => Call<int>(t, x), new TracedComparer<int>(trace)),
            "MinBy-nint-int" => nullables().MinBy(x => Call<int>(t, x)),
            "Aggregate-f" => ints.Aggregate((a, x) => Call<int>(t, a, x)),
            "Aggregate-sf" => ints.Aggregate(7, (a, x) => Call<int>(t, a, x)),
            "Aggregate-sfr" => ints.Aggregate("s", (a, x) => Call<string>(t, a, x), a => Call<int>(t + 1, a)),
            _ => strings().Aggregate((a, x) => Call<string?>(t, a, x)),
        };
        return RulesDifferential.Answer(Run, trace);
    }

    public static Differential.Outcome Interpreted(Program program, GenericSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var slots = spec.Slots();
        var arguments = new List<object?> { RulesDifferential.Make(runtime, data, trace) };
        switch (spec.Case)
        {
            case "MinC-int" or "MinByC-int-int" or "MaxByC-string-int": arguments.Add(new TracedComparer<int>(trace)); break;
            case "MinC-nint": arguments.Add(new TracedComparer<int?>(trace)); break;
            case "MaxC-string": arguments.Add(new TracedComparer<string?>(trace)); break;
            case "Aggregate-sf": arguments.Add(7); break;
            case "Aggregate-sfr": arguments.Add("s"); break;
        }
        object? Slot(SlotId id, object?[] values) => RulesDifferential.Traced(trace, $"f{id.Value}({string.Join(",", values)})", slots[id.Value](values));
        return RulesDifferential.Answer(() => new Interpreter(program, [.. arguments], Slot).Run(), trace);
    }

    public static Program? Compile(GenericSpec spec) => SiteCompiler.Compile(spec.Plan()) is Compiled compiled ? compiled.Program : null;

    public static List<string> Mismatches(IEnumerable<GenericSpec> specs, out int compiled, out int declined, int limit = 10)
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

/// <summary>A comparer of equality the interpreter can call without knowing the type argument: the test-side stand-in of an `IEqualityComparer&lt;T&gt;` value.</summary>
internal interface IBoxedEquality
{
    bool EqualsBoxed(object? left, object? right);

    int HashBoxed(object? value);
}

internal sealed class TracedEquality<T>(List<string> trace) : IEqualityComparer<T>, IBoxedEquality
{
    public bool Equals(T? left, T? right)
    {
        trace.Add($"e({left},{right})");
        return EqualityComparer<T>.Default.Equals(left, right);
    }

    public int GetHashCode(T value)
    {
        trace.Add($"h({value})");
        return EqualityComparer<T>.Default.GetHashCode(value!);
    }

    public bool EqualsBoxed(object? left, object? right) => Equals((T?)left, (T?)right);

    public int HashBoxed(object? value) => GetHashCode((T)value!);
}

internal sealed class DefaultBoxedEquality : IBoxedEquality
{
    public static readonly DefaultBoxedEquality Instance = new();

    public bool EqualsBoxed(object? left, object? right) => Equals(left, right);

    public int HashBoxed(object? value) => value?.GetHashCode() ?? 0;
}

/// <summary>The boxed comparer as the `IEqualityComparer&lt;object&gt;` of the interpreter's sets and dictionaries.</summary>
internal sealed class BoxedEqualityAdapter(IBoxedEquality inner) : IEqualityComparer<object?>
{
    public new bool Equals(object? left, object? right) => inner.EqualsBoxed(left, right);

    public int GetHashCode(object? value) => inner.HashBoxed(value);
}

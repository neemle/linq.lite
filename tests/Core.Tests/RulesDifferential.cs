using System.Collections.ObjectModel;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

// The differential of the rules (docs/design-stage-composition.md, 11.2): a plan is compiled by the rules and its program runs in the interpreter; the same chain runs as real System.Linq. The answer (or the kind of exception) and the whole trace (every
// lambda call, and for a sequence source every enumerator event) must be equal, with no tolerance. A source of an opaque static type runs over every run-time class it can have, which is how the registry of opaque combinations is derived.
internal enum Runtime
{
    Array, List, Sequence, ReadOnlyList, IteratorWhere, IteratorSelect, IteratorWhereList, IteratorSelectList,
    IteratorWhereSelect, Range, Repeat, Empty, Reversed, SkipPartition, TakePartition, Concatenated, Appended, Prepended, DefaultIfEmpty,
    /// <summary>A List subclass that reimplements the interface Count and logs it: only the differentials that name it run over it.</summary>
    DispatchList,
    LargeList,
    CountingList,
    NegativeOne,
    NegativeTwo,
    NegativeThree,
    /// <summary>A user IList that logs its members (count, indexer, enumerator, Contains, CopyTo): only the differentials that name it run over it.</summary>
    TracedList,
    /// <summary>A sealed collection that is no list and logs its members (count, enumerator, Contains, CopyTo): only the differentials that name it run over it.</summary>
    TracedCollection,
}

internal enum StaticSource { Array, List, UserSealedIList, OpaqueEnumerable, OpaqueIList, UserSealedCollection }

internal sealed record PlanSpec(StaticSource Source, string Shape, int Shift, string Terminal, int Argument)
{
    public override string ToString() => $"{Source} {Shape}+{Shift} {Terminal}({Argument})";

    public Source PlanSource => Source switch
    {
        StaticSource.Array => new ArraySource(new ElementType("int")),
        StaticSource.List => new ListSource(new ElementType("int")),
        StaticSource.UserSealedIList => new UserSealedIListSource(new ElementType("int"), "global::Sample.SealedList"),
        StaticSource.UserSealedCollection => new UserSealedCollectionSource(new ElementType("int"), "global::Sample.SealedBag"),
        StaticSource.OpaqueIList => new OpaqueSource(new ElementType("int"), true, true),
        _ => new OpaqueSource(new ElementType("int")),
    };

    public Runtime[] Runtimes => Source switch
    {
        StaticSource.Array => [Runtime.Array],
        StaticSource.List => [Runtime.List],
        StaticSource.UserSealedIList => [Runtime.ReadOnlyList],
        StaticSource.UserSealedCollection => [Runtime.TracedCollection],
        StaticSource.OpaqueIList => [Runtime.Array, Runtime.List, Runtime.ReadOnlyList],
        _ =>
        [
            .. Enum.GetValues<Runtime>().Where(r => r is not
                (Runtime.DispatchList or Runtime.LargeList or Runtime.CountingList or Runtime.NegativeOne
                    or Runtime.NegativeTwo or Runtime.NegativeThree or Runtime.TracedList or Runtime.TracedCollection)),
        ],
    };

    /// <summary>The lambda variant of each slot in plan order: the operators, then the predicate of the terminal.</summary>
    public (bool Predicate, int Variant)[] Lambdas
    {
        get
        {
            var all = Shape.Select(c => c == 'W').ToList();
            if (HasPredicate) all.Add(true);
            return [.. all.Select((predicate, i) => (predicate, (i + Shift) % 3))];
        }
    }

    /// <summary>The terminal takes a predicate: `Count(p)`, `SingleOrDefault(p,d)`.</summary>
    public bool HasPredicate => Terminal.Contains("(p", StringComparison.Ordinal);

    /// <summary>The terminal takes the `defaultValue` of SingleOrDefault.</summary>
    public bool HasDefault => Terminal.EndsWith("d)", StringComparison.Ordinal);

    /// <summary>The name of the operator without the shape of its arguments: `Single` for `Single(p)`.</summary>
    public string Name => Terminal.Contains('(') ? Terminal[..Terminal.IndexOf('(')] : Terminal;

    public QueryPlan Plan()
    {
        var builder = PlanBuilder.From(PlanSource);
        foreach (var c in Shape) _ = c == 'W' ? builder.Where() : builder.Select(new ElementType("int"));
        var p = HasPredicate;
        return Name switch
        {
            "Count" => builder.Count(p),
            "LongCount" => builder.Count(p, null, true),
            "Any" => builder.Any(p),
            "All" => builder.All(),
            "First" => builder.First(false, p),
            "FirstOrDefault" => builder.First(true, p),
            "Single" => builder.Single(false, p),
            "SingleOrDefault" => builder.Single(true, p, HasDefault),
            "Last" => builder.Last(false, p),
            "LastOrDefault" => builder.Last(true, p),
            "ElementAt" => builder.ElementAt(false),
            "ElementAtOrDefault" => builder.ElementAt(true),
            "Contains" => builder.Contains(),
            "ToArray" => builder.ToArray(),
            _ => builder.ToList(),
        };
    }
}

internal static class RulesDifferential
{
    public static readonly int[][] Data = [[], [3], [1, 2, 3, 4, 5, 6], [6, 5, 4, 3, 2, 1, 0], [4, 4, 2], [7, 7, 7, 9, 8, 7]];

    private static readonly string[] Plain = ["Count", "LongCount", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "Single", "SingleOrDefault", "ToArray", "ToList"];
    private static readonly string[] WithPredicate = ["Count(p)", "LongCount(p)", "Any(p)", "All(p)", "First(p)", "FirstOrDefault(p)", "Last(p)", "LastOrDefault(p)", "Single(p)", "SingleOrDefault(p)"];

    public static IEnumerable<PlanSpec> All(params StaticSource[] sources)
    {
        foreach (var shape in Shapes(3))
            foreach (var shift in new[] { 0, 1 })
                foreach (var source in sources)
                {
                    foreach (var terminal in Plain.Concat(WithPredicate)) yield return new PlanSpec(source, shape, shift, terminal, 0);
                    foreach (var index in new[] { -1, 0, 2, 9 })
                        foreach (var terminal in new[] { "ElementAt", "ElementAtOrDefault" }) yield return new PlanSpec(source, shape, shift, terminal, index);
                    foreach (var value in new[] { 2, 3, 12 }) yield return new PlanSpec(source, shape, shift, "Contains", value);
                    foreach (var terminal in new[] { "SingleOrDefault(d)", "SingleOrDefault(p,d)" }) yield return new PlanSpec(source, shape, shift, terminal, 99);
                }
    }

    private static IEnumerable<string> Shapes(int length)
    {
        var level = new List<string> { "" };
        yield return "";
        for (var i = 0; i < length; i++)
        {
            level = [.. level.SelectMany(prefix => new[] { prefix + "W", prefix + "S" })];
            foreach (var shape in level) yield return shape;
        }
    }

    /// <summary>Whether a run-time class can deliver these items: a range is consecutive, a repeat is one value, empty is empty, and the iterators that are built from a first or a last item need one.</summary>
    internal static bool Applicable(Runtime runtime, int[] data) => runtime switch
    {
        Runtime.Range => data.Zip(data.Skip(1)).All(p => p.Second == p.First + 1),
        Runtime.Repeat => data.Distinct().Count() <= 1,
        Runtime.Empty => data.Length == 0,
        Runtime.Appended or Runtime.Prepended or Runtime.DefaultIfEmpty => data.Length > 0,
        _ => true,
    };

    // The source of a run: the runtime class and the trace its events go to.
    internal static IEnumerable<int> Make(Runtime runtime, int[] data, List<string> trace) => runtime switch
    {
        Runtime.IteratorWhereSelect => data.Where(v => Traced(trace, $"p({v})", true)).Select(v => Traced(trace, $"q({v})", v)),
        Runtime.Range => Enumerable.Range(data.Length == 0 ? 0 : data[0], data.Length),
        Runtime.Repeat => Enumerable.Repeat(data.Length == 0 ? 0 : data[0], data.Length),
        Runtime.Empty => Enumerable.Empty<int>(),
        Runtime.Reversed => Enumerable.Reverse(Enumerable.Reverse(data).ToArray()),
        Runtime.SkipPartition => new[] { -1 }.Concat(data).ToArray().Skip(1),
        Runtime.TakePartition => data.Concat([-1]).ToArray().Take(data.Length),
        Runtime.Concatenated => data.Take(data.Length / 2).Concat(data.Skip(data.Length / 2)),
        Runtime.Appended => data.Take(data.Length - 1).Append(data[^1]),
        Runtime.Prepended => data.Skip(1).Prepend(data[0]),
        Runtime.DefaultIfEmpty => data.DefaultIfEmpty(),
        Runtime.DispatchList => new DispatchList(data, trace),
        Runtime.LargeList => new LargeList(data, trace),
        Runtime.CountingList => new CountingList(data, trace),
        Runtime.NegativeOne => new NegativeList(data, trace, -1),
        Runtime.NegativeTwo => new NegativeList(data, trace, -2),
        Runtime.NegativeThree => new NegativeList(data, trace, -3),
        Runtime.TracedList => new TracedList(data, trace),
        Runtime.TracedCollection => new TracedCollection(data, trace),
        Runtime.Array => data,
        Runtime.List => new List<int>(data),
        Runtime.Sequence => new TracedSource(data, trace),
        Runtime.ReadOnlyList => new ReadOnlyCollection<int>(data),
        Runtime.IteratorWhere => data.Where(v => Traced(trace, $"p({v})", true)),
        Runtime.IteratorSelect => data.Select(v => Traced(trace, $"q({v})", v)),
        Runtime.IteratorWhereList => new List<int>(data).Where(v => Traced(trace, $"p({v})", true)),
        _ => new List<int>(data).Select(v => Traced(trace, $"q({v})", v)),
    };

    internal static T Traced<T>(List<string> trace, string call, T value)
    {
        trace.Add($"{call}={value}");
        return value;
    }

    public static Differential.Outcome Linq(PlanSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var chain = Make(runtime, data, trace);
        var lambdas = spec.Lambdas;
        for (var i = 0; i < spec.Shape.Length; i++)
        {
            var (predicate, variant) = lambdas[i];
            if (predicate) { var f = Lambdas.Predicate(variant); chain = chain.Where(v => Traced(trace, $"w{variant}({v})", f(v))); }
            else { var f = Lambdas.Selector(variant); chain = chain.Select(v => Traced(trace, $"s{variant}({v})", f(v))); }
        }
        Func<int, bool>? terminalPredicate = null;
        if (spec.HasPredicate)
        {
            var (_, variant) = lambdas[^1];
            var f = Lambdas.Predicate(variant);
            terminalPredicate = v => Traced(trace, $"w{variant}({v})", f(v));
        }
        return Answer(() => Terminal(chain, spec, terminalPredicate), trace);
    }

    private static object? Terminal(IEnumerable<int> chain, PlanSpec spec, Func<int, bool>? p) => spec.Name switch
    {
        "Count" => p == null ? chain.Count() : chain.Count(p),
        "LongCount" => p == null ? chain.LongCount() : chain.LongCount(p),
        "Any" => p == null ? chain.Any() : chain.Any(p),
        "All" => chain.All(p!),
        "First" => p == null ? chain.First() : chain.First(p),
        "FirstOrDefault" => p == null ? chain.FirstOrDefault() : chain.FirstOrDefault(p),
        "Single" => p == null ? chain.Single() : chain.Single(p),
        "SingleOrDefault" => (p, spec.HasDefault) switch
        {
            (null, false) => chain.SingleOrDefault(),
            (null, true) => chain.SingleOrDefault(spec.Argument),
            (_, false) => chain.SingleOrDefault(p),
            _ => chain.SingleOrDefault(p, spec.Argument),
        },
        "Last" => p == null ? chain.Last() : chain.Last(p),
        "LastOrDefault" => p == null ? chain.LastOrDefault() : chain.LastOrDefault(p),
        "ElementAt" => chain.ElementAt(spec.Argument),
        "ElementAtOrDefault" => chain.ElementAtOrDefault(spec.Argument),
        "Contains" => chain.Contains(spec.Argument),
        "ToArray" => chain.ToArray(),
        _ => chain.ToList(),
    };

    public static Differential.Outcome Interpreted(Program program, PlanSpec spec, Runtime runtime, int[] data)
    {
        var trace = new List<string>();
        var lambdas = spec.Lambdas;
        var arguments = new List<object?> { Make(runtime, data, trace) };
        if (spec.Terminal is "ElementAt" or "ElementAtOrDefault" or "Contains" || spec.HasDefault) arguments.Add(spec.Argument);
        object? Slot(SlotId id, object?[] values)
        {
            var (predicate, variant) = lambdas[id.Value];
            var value = (int)values[0]!;
            return predicate ? Traced(trace, $"w{variant}({value})", Lambdas.Predicate(variant)(value)) : Traced(trace, $"s{variant}({value})", Lambdas.Selector(variant)(value));
        }
        return Answer(() => new Interpreter(program, [.. arguments], Slot).Run(), trace);
    }

    internal static Differential.Outcome Answer(Func<object?> run, List<string> trace)
    {
        string answer;
        try { answer = Text(run()); }
        catch (ArgumentNullException exception) { answer = "ArgumentNullException:" + exception.ParamName; }
        catch (ArgumentOutOfRangeException) { answer = "ArgumentOutOfRangeException"; }
        catch (InvalidOperationException) { answer = "InvalidOperationException"; }
        catch (IndexOutOfRangeException) { answer = "IndexOutOfRangeException"; }
        catch (OverflowException) { answer = "OverflowException"; }
        catch (OutOfMemoryException) { answer = "OutOfMemoryException"; }
        catch (InvalidCastException) { answer = "InvalidCastException"; }
        catch (ArgumentException exception) { answer = "ArgumentException:" + exception.GetType().Name; }
        return new Differential.Outcome(answer, string.Join(" ", trace));
    }

    internal static string Text(object? value) => value switch
    {
        null => "null",
        string text => text,
        System.Collections.IEnumerable items => "[" + string.Join(",", items.Cast<object?>().Select(Text)) + "]",
        double number => number.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
        float number => number.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
        decimal number => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "null",
    };

    public static Program? Compile(PlanSpec spec) => SiteCompiler.Compile(spec.Plan()) is Compiled compiled ? compiled.Program : null;

    /// <summary>The differences between System.Linq and the program of each compiled plan, for the first few; plans that are declined are counted in <paramref name="declined"/>.</summary>
    public static List<string> Mismatches(IEnumerable<PlanSpec> specs, out int compiled, out int declined, Func<Program, Program>? mutate = null, int limit = 10)
    {
        var found = new List<string>();
        var count = 0;
        (compiled, declined) = (0, 0);
        foreach (var spec in specs)
        {
            var program = Compile(spec);
            if (program == null) { declined++; continue; }
            compiled++;
            if (mutate != null) program = mutate(program);
            foreach (var runtime in spec.Runtimes)
                foreach (var data in Data.Where(d => Applicable(runtime, d)))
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

/// <summary>A List&lt;int&gt; subclass that reimplements the interface Count: the BCL reads a List through the concrete Count in a projection and through the interface member in `TryGetNonEnumeratedCount`.</summary>
internal sealed class DispatchList(IEnumerable<int> items, List<string> trace) : List<int>(items), ICollection<int>
{
    int ICollection<int>.Count
    {
        get
        {
            trace.Add("dispatch:count");
            return Count;
        }
    }
}

internal sealed class LargeList(IEnumerable<int> items, List<string> trace) : List<int>(items), IList<int>
{
    int ICollection<int>.Count
    {
        get
        {
            trace.Add("large:count");
            return int.MaxValue;
        }
    }

    int IList<int>.this[int index]
    {
        get
        {
            trace.Add("large:item" + index);
            return 42;
        }
        set => throw new NotSupportedException();
    }
}

internal sealed class CountingList(IEnumerable<int> items, List<string> trace) : List<int>(items), IList<int>
{
    int ICollection<int>.Count
    {
        get
        {
            trace.Add("counting:count");
            return Count;
        }
    }

    int IList<int>.this[int index]
    {
        get
        {
            trace.Add("counting:item" + index);
            return ((List<int>)this)[index];
        }
        set => throw new NotSupportedException();
    }
}

internal sealed class NegativeList(IEnumerable<int> items, List<string> trace, int reported)
    : List<int>(items), IList<int>
{
    int ICollection<int>.Count
    {
        get
        {
            trace.Add("negative:count");
            return reported;
        }
    }

    int IList<int>.this[int index]
    {
        get
        {
            trace.Add("negative:item" + index);
            return 42;
        }
        set => throw new NotSupportedException();
    }
}

/// <summary>A user IList&lt;int&gt; that logs what it is asked, so that a program that reads a count, an item or an enumerator the BCL does not read differs in the trace.</summary>
internal sealed class TracedList(IEnumerable<int> items, List<string> trace) : IList<int>
{
    private readonly int[] data = [.. items];

    public int Count { get { trace.Add("l:count"); return data.Length; } }

    public bool IsReadOnly => true;

    public int this[int index]
    {
        get { trace.Add("l:item" + index); return data[index]; }
        set => throw new NotSupportedException();
    }

    public IEnumerator<int> GetEnumerator() { trace.Add("l:get"); return ((IEnumerable<int>)data).GetEnumerator(); }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(int item) { trace.Add("l:contains"); return Array.IndexOf(data, item) >= 0; }

    public int IndexOf(int item) { trace.Add("l:indexof"); return Array.IndexOf(data, item); }

    public void CopyTo(int[] array, int index) { trace.Add("l:copy"); data.CopyTo(array, index); }

    public void Add(int item) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public void Insert(int index, int item) => throw new NotSupportedException();

    public bool Remove(int item) => throw new NotSupportedException();

    public void RemoveAt(int index) => throw new NotSupportedException();
}

/// <summary>A sealed ICollection&lt;int&gt; that is no list and logs what it is asked, so that a program that reads a count, a copy or an enumerator the BCL does not read differs in the trace.</summary>
internal sealed class TracedCollection(IEnumerable<int> items, List<string> trace) : ICollection<int>
{
    private readonly int[] data = [.. items];

    public int Count { get { trace.Add("c:count"); return data.Length; } }

    public bool IsReadOnly => true;

    public IEnumerator<int> GetEnumerator() { trace.Add("c:get"); return ((IEnumerable<int>)data).GetEnumerator(); }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(int item) { trace.Add("c:contains"); return Array.IndexOf(data, item) >= 0; }

    public void CopyTo(int[] array, int index) { trace.Add("c:copy"); data.CopyTo(array, index); }

    public void Add(int item) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public bool Remove(int item) => throw new NotSupportedException();
}

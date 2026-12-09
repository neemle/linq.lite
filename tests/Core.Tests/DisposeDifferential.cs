using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Plan;

// The disposal of a source whose Dispose throws. The iterators of System.Linq dispose the enumerator when MoveNext
// finds its end and clear their reference only after that call returned, so the disposal of the iterator by the
// terminal calls Dispose again and the second exception is the one that surfaces (AppendPrepend.cs and
// DefaultIfEmpty.cs, `Dispose`). An answer that reads the sequence with a foreach of its own disposes once.
internal static class DisposeDifferential
{
    public static void LongCountDisposesAgain()
    {
        var plan = new AppendSpec(StaticSource.OpaqueEnumerable, "A", 0, "LongCount").Plan();
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, "LongCount over an Append of a sequence was not compiled");
        var program = ((Compiled)outcome).Program;
        var source = new TracedSource([], [], failing: true);
        try
        {
            _ = new Interpreter(program, [source, 9], (_, _) => null).Run();
        }
        catch (InvalidOperationException ex)
        {
            Harness.Require(source.Disposals == 2 && ex.Message == "dispose 2",
                $"expected dispose 2 after two calls; got {ex.Message}, {source.Disposals} call(s)");
            return;
        }
        Harness.Require(false, "expected a disposal exception");
    }

    public static void EqualsLinq()
    {
        var found = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var compiled = 0;
        foreach (var spec in AppendDifferential.All(StaticSource.OpaqueEnumerable).Where(Flat))
        {
            if (SiteCompiler.Compile(spec.Plan()) is not Compiled outcome) continue;
            compiled++;
            foreach (var data in AppendDifferential.Data) Compare(spec, outcome, data, found);
        }
        Harness.Require(found.Count == 0, found.Count + " chains differ: " + Environment.NewLine
            + string.Join(Environment.NewLine, found.Select(pair => pair.Key + " " + pair.Value)));
        Harness.Require(compiled > 40, "only " + compiled + " plans compiled");
    }

    // Append and Prepend directly over the source, and the Where and Select over them. Left out are the chains with a
    // Where or a Select under an Append or a Prepend, because some of them still differ from System.Linq when Dispose
    // throws (LINQ-109): `Any` over an Append of a Where over the source, which the sink answers with one call more,
    // and a Select then a Where under an Append or a Prepend, which the sink does not answer, with one call fewer.
    private static bool Flat(AppendSpec spec) => spec.Shape.TrimEnd('W', 'S').All(c => c is 'A' or 'P');

    // One line for each shape and terminal that differs: the first data that shows it.
    private static void Compare(AppendSpec spec, Compiled outcome, int[] data, SortedDictionary<string, string> found)
    {
        static IEnumerable<int> Failing(int[] items, List<string> trace) =>
            new TracedSource(items, trace, failing: true);
        var expected = AppendDifferential.Linq(spec, Runtime.Sequence, data, Failing);
        var actual = AppendDifferential.Interpreted(outcome.Program, spec, Runtime.Sequence, data, Failing);
        var key = spec.Shape + " " + spec.Case;
        if (expected == actual) return;
        found.TryAdd(key, $"over [{string.Join(",", data)}]: linq {expected} / program {actual}");
    }
}

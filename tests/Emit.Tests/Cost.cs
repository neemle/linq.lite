using System.Diagnostics;
using System.Globalization;
using Neemle.CSharpComposer.Rendering;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Emit;

// The measurement of section 8.7: the trivial site is built both ways, and the time and the allocation of lowering plus rendering per helper are printed against the string emission for the same site. It is a measurement, not a gate: the check that
// runs it only requires that both emissions produced a helper. The numbers are read from the log of the hosted CI run (the line starts with EMIT-COST-COMPARE).
internal static class Cost
{
    private const int Warmup = 200;
    private const int Rounds = 3000;
    private const int PerDocument = 50;

    public static void Report()
    {
        var spec = new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Where, 0), new StepSpec(StepKind.Skip, 1), new StepSpec(StepKind.Take, 2), new StepSpec(StepKind.Select, 0)], ConsumerKind.Count);
        var site = TrivialSite.Build(spec);
        var options = EmitOptions.Default;
        var queries = Enumerable.Range(0, PerDocument).Select(i => LinqLiteEmitter.BuildHelper(site.Program, "Query" + i, options)).ToList();
        Harness.Require(queries.All(q => q.Succeeded), "the trivial site was not lowered");
        Harness.Require(LinqLiteEmitter.RenderHelpers(queries, options).Length > 0 && OldEmission.Helper(0).Length > 0, "an emission is empty");

        var lower = Measure(() => LinqLiteEmitter.BuildHelper(site.Program, "Query0", options));
        var renderOne = Measure(() => LinqLiteEmitter.RenderHelpers([queries[0]], options));
        var renderMany = Measure(() => LinqLiteEmitter.RenderHelpers(queries, options), Rounds / PerDocument);
        var unvalidated = Measure(() => LinqLiteEmitter.RenderHelpers(queries, options, new RenderOptions { Validate = false }), Rounds / PerDocument);
        var strings = Measure(() => OldEmission.Helper(0));
        var composerOne = (lower.Micros + renderOne.Micros, lower.Bytes + renderOne.Bytes);
        var composerMany = (lower.Micros + renderMany.Micros / PerDocument, lower.Bytes + renderMany.Bytes / PerDocument);
        Console.WriteLine($"EMIT-COST-COMPARE site={spec} rounds={Rounds} (microseconds and bytes per helper)");
        Console.WriteLine($"EMIT-COST-COMPARE lower: {Format(lower)}; render, one helper per document: {Format(renderOne)}; render, {PerDocument} helpers per document: {Format((renderMany.Micros / PerDocument, renderMany.Bytes / PerDocument))}");
        Console.WriteLine($"EMIT-COST-COMPARE composer, one per document: {Format(composerOne)}; composer, {PerDocument} per document: {Format(composerMany)}; string emission: {Format(strings)}");
        Console.WriteLine($"EMIT-COST-COMPARE lever, {PerDocument} helpers per document rendered without the validator: {Format((unvalidated.Micros / PerDocument, unvalidated.Bytes / PerDocument))} per helper");
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"EMIT-COST-COMPARE ratio composer/strings (one per document): time {composerOne.Item1 / strings.Micros:F1}x, allocation {(double)composerOne.Item2 / strings.Bytes:F1}x; ({PerDocument} per document): time {composerMany.Item1 / strings.Micros:F1}x, allocation {(double)composerMany.Item2 / strings.Bytes:F1}x"));
    }

    private static (double Micros, long Bytes) Measure(Func<object> work, int rounds = Rounds)
    {
        for (var i = 0; i < Warmup / 10 + 1; i++) work();
        GC.Collect();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var clock = Stopwatch.StartNew();
        for (var i = 0; i < rounds; i++) work();
        clock.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        return (clock.Elapsed.TotalMilliseconds * 1000 / rounds, allocated / rounds);
    }

    private static string Format((double Micros, long Bytes) cost) => string.Create(CultureInfo.InvariantCulture, $"{cost.Micros:F1} us, {cost.Bytes} B");
}

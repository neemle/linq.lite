using System.Reflection;
using LinqLite.Emit.Core;
using Microsoft.CodeAnalysis;
using Xunit;
using Query = System.Func<
    System.Func<object>, System.Func<int, object>, System.Func<int, string, object>, int, object>;

namespace LinqLite.Integration.Tests;

// One consumer built twice, with the core's kernels and without the generator, and both run in this process.
internal sealed class PlanConsumer
{
    private static readonly Dictionary<string, string> Switched = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteCore"] = "true",
    };

    private static readonly Dictionary<string, string> Kept = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
    };

    private const int Attempts = 5;

    private readonly Query[] _core;

    private readonly Query[] _linq;

    private readonly Lazy<Query[]> _old;

    public PlanConsumer(IReadOnlyList<PlanSite> sites)
    {
        Sites = sites;
        var program = PlanQuery.Program(sites);
        _core = Loaded(Core(program, sites.Count), sites.Count);
        var classic = Harness.Image(program, OptimizationLevel.Debug, generated: false);
        Assert.Empty(classic.Errors.Take(3));
        _linq = Loaded(classic.Image, sites.Count);
        _old = new(() => Loaded(Emitted(Harness.Generate(program, Kept)), sites.Count));
    }

    public IReadOnlyList<PlanSite> Sites { get; }

    public string? FirstDifference(int at, IEnumerable<PlanSituation> situations)
    {
        var site = Sites[at];
        foreach (var situation in situations)
        {
            var wanted = Answer(_linq[at], site, situation);
            var got = Answer(_core[at], site, situation);
            if (wanted != got)
            {
                return $"{site}, {situation}\n  System.Linq: {wanted}\n  the core:    {got}";
            }
        }

        return null;
    }

    // The bytes of a later call of each build over one situation; null where the call throws. Partway through a run
    // the tiered JIT stops putting objects of code all three share on the heap, so a reading of the core counts only
    // between two readings of the baselines that agree. The core is read once for each such pair, never picked.
    public (long Core, long Linq, long Old)? Allocated(int at, PlanSituation situation)
    {
        var old = _old.Value[at];
        var before = Baselines(at, old, situation);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var core = Bytes(_core[at], Sites[at], situation);
            var after = Baselines(at, old, situation);
            if (before == after)
            {
                return core is { } own && after is ({ } linq, { } kept) ? (own, linq, kept) : null;
            }

            before = after;
        }

        Assert.Fail($"{Sites[at]}, {situation}: the baselines never read the same before and after the core");
        return null;
    }

    private (long? Linq, long? Old) Baselines(int at, Query old, PlanSituation situation) =>
        (Bytes(_linq[at], Sites[at], situation), Bytes(old, Sites[at], situation));

    private static long? Bytes(Query query, PlanSite site, PlanSituation situation)
    {
        Answer(query, site, situation);
        var world = new PlanWorld(site.Links, site.Sink, situation);
        var generated = site.Source is SourceKind.Range or SourceKind.Repeat;
        Func<object> source = () => generated ? world.Start() : world.Source()!;
        Func<int, object> argument = link => world.Passed(link)!;
        Func<int, string, object> given = (at, name) => world.Given(at, name)!;
        try
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            query(source, argument, given, situation.Size);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string Answer(Query query, PlanSite site, PlanSituation situation)
    {
        var world = new PlanWorld(site.Links, site.Sink, situation);
        var generated = site.Source is SourceKind.Range or SourceKind.Repeat;
        return PlanAnswer.Of(world, () => query(
            () => generated ? world.Start() : world.Source()!,
            link => world.Passed(link)!,
            (at, name) => world.Given(at, name)!,
            situation.Size));
    }

    // Every site must have been taken by the core, or the comparison would be of the old emitter.
    private static byte[] Core(string program, int sites)
    {
        var run = Harness.Generate(program, Switched);
        Assert.Equal(sites, run.Sources.Count(text => text.Contains(" Walk(", StringComparison.Ordinal)));
        return Emitted(run);
    }

    private static byte[] Emitted(GeneratedRun run)
    {
        using var image = new MemoryStream();
        var emitted = run.Output.Emit(image);
        Assert.Empty(emitted.Diagnostics.Where(one => one.Severity == DiagnosticSeverity.Error).Take(3));
        return image.ToArray();
    }

    private static Query[] Loaded(byte[] image, int sites)
    {
        var program = Assembly.Load(image).GetType("PlanProgram")!;
        return
        [
            .. Enumerable.Range(0, sites).Select(at => program.GetMethod("Q" + at)!.CreateDelegate<Query>()),
        ];
    }
}

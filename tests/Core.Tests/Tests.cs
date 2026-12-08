using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

// The checks of Core.Tests. No test row uses the reflection calls the ReflectionGate bans.
internal static class Tests
{
    private static int Main(string[] args) => Harness.Run(args, "Core.Tests",
    [
        ("the builder refuses a second declaration of a local", RefusesSecondDeclaration),
        ("the builder refuses a second declaration of a slot and records a support kind once", SlotsAndRequires),
        ("the fold of skip, take and count declares each counter once and guards the loop", FoldShape),
        ("the program of a trivial site equals System.Linq in answer and trace over a sequence source (every chain up to three steps)", () => Equal(TrivialSite.All(3, SourceKind.Sequence).Where(NoFusion))),
        ("the program of a trivial site equals System.Linq in answer and lambda trace over a list and an array (chains up to two steps)", () => Equal(TrivialSite.All(2, SourceKind.List, SourceKind.Array))),
        ("a take of zero never takes the enumerator and a take does not ask the source for another element", TakeAsksNoMore),
        ("a program with nested loops, edges to the outer level and a done edge runs as the plain loops it stands for", NestedLoops),
        ("planted control: a program without the guard of its take differs from System.Linq", PlantedGuardless),
        ("planted control: a program with a lambda called twice differs from System.Linq in the trace", PlantedDoubleCall),
    ]);

    /// <summary>
    /// Two range steps (Skip or Take) with nothing but Selects between them are fused by the BCL into one range, which it can decide without enumerating the source; that fusion is a rule of a later PR (3.6), not of the fold, so the chains that
    /// contain it are left to that PR's test.
    /// </summary>
    private static bool NoFusion(SiteSpec spec)
    {
        var steps = spec.Steps.Where(s => s.Kind != StepKind.Select).ToArray();
        return !steps.Zip(steps.Skip(1)).Any(p => IsRange(p.First) && IsRange(p.Second));
    }

    private static bool IsRange(StepSpec step) => step.Kind is StepKind.Skip or StepKind.Take;

    private static void Equal(IEnumerable<SiteSpec> specs)
    {
        var found = Differential.Mismatches(specs);
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    private static void RefusesSecondDeclaration()
    {
        var builder = new ProgramBuilder();
        var local = builder.NewLocal("count", new TypeRef("int"));
        builder.DeclareLocal(local, new IntConst(0));
        var refused = false;
        try { builder.DeclareLocal(local, new IntConst(1)); }
        catch (InvalidOperationException) { refused = true; }
        Harness.Require(refused, "the second declaration of the same handle was accepted");
        builder.DeclareLocal(builder.NewLocal("count", new TypeRef("int")), null);
    }

    private static void SlotsAndRequires()
    {
        var builder = new ProgramBuilder();
        builder.AddSlot(new SlotId(0), new TypeRef("global::System.Func<int, bool>"), null);
        var refused = false;
        try { builder.AddSlot(new SlotId(0), new TypeRef("global::System.Func<int, bool>"), null); }
        catch (InvalidOperationException) { refused = true; }
        Harness.Require(refused, "the second declaration of the same slot was accepted");
        builder.Require(new SupportKind("Neemle.LinqLite.Runtime.ArrayBuilder`1"));
        builder.Require(new SupportKind("Neemle.LinqLite.Runtime.ArrayBuilder`1"));
        var program = builder.Build(new TypeRef("int"), [], [new Return(new IntConst(0))]);
        Harness.Require(program.Requires.Length == 1, "a support kind needed twice is listed " + program.Requires.Length + " times");
    }

    private static void FoldShape()
    {
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Skip, 2), new StepSpec(StepKind.Take, 2)], ConsumerKind.Count));
        var body = site.Program.Body;
        var declared = body.OfType<Declare>().Select(d => d.Local.Hint).ToArray();
        Harness.Require(declared.SequenceEqual(["skip", "remaining", "count"]), "declared: " + string.Join(",", declared));
        var loop = body.OfType<EnumerateLoop>().Single();
        Harness.Require(loop.Guard is Binary { Op: BinaryOp.Greater }, "the take counter is not the guard of the loop");
        Harness.Require(body[^1] is Return { Value: LocalRef }, "the count is not returned after the loop");
        Harness.Require(site.Program.Returns == new TypeRef("int"), "the result type is " + site.Program.Returns.Display);
    }

    private static void NestedLoops()
    {
        var program = NestedSite.Build();
        int[][][] cases = [[], [[]], [[1, 2, 3]], [[1, 0, 3], [4, 5]], [[1, 7, 3, 7], [8, 9, 9], [2]], [[1, 2], [-1, 5], [3]], [[1, 2], [99, 5], [3]], [[0], [0, 1], [7], [8], [1, 1]]];
        foreach (var rows in cases)
        {
            var actual = new Interpreter(program, [rows], (_, _) => throw new InvalidOperationException("no slots")).Run();
            Harness.Require(Equals(actual, NestedSite.Reference(rows)), $"rows {string.Join(";", rows.Select(r => string.Join(",", r)))}: program {actual}, plain loops {NestedSite.Reference(rows)}");
        }
    }

    private static void TakeAsksNoMore()
    {
        var zero = Differential.Linq(new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Take, 0)], ConsumerKind.Count), [1, 2, 3]);
        Harness.Require(zero.Trace == "", "System.Linq took the enumerator for a take of zero: " + zero);
        var two = Differential.Linq(new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Take, 2)], ConsumerKind.Count), [1, 2, 3]);
        Harness.Require(two.Trace == "GetEnumerator MoveNext=1 MoveNext=2 Dispose", "System.Linq asked for more than the take count: " + two);
        var site = TrivialSite.Build(new SiteSpec(SourceKind.Sequence, [new StepSpec(StepKind.Take, 0)], ConsumerKind.Count));
        Harness.Require(Differential.Interpreted(site, [1, 2, 3]).Trace == "", "the program took the enumerator for a take of zero");
    }

    private static void PlantedGuardless()
    {
        Func<Site, Site> mutate = site => site with { Program = site.Program with { Body = [.. site.Program.Body.Select(WithoutGuard)] } };
        var found = Differential.Mismatches(TrivialSite.All(1, SourceKind.Sequence).Where(s => s.Steps.Any(t => t.Kind == StepKind.Take)), mutate);
        Harness.Require(found.Count > 0, "the differential did not notice a loop without its guard");
    }

    private static Stmt WithoutGuard(Stmt statement) => statement is EnumerateLoop loop ? loop with { Guard = null } : statement;

    private static void PlantedDoubleCall()
    {
        Func<Site, Site> mutate = site => site with { Program = site.Program with { Body = [.. site.Program.Body.Select(Doubled)] } };
        var found = Differential.Mismatches(TrivialSite.All(1, SourceKind.Sequence).Where(s => s.Steps.Any(t => t.Kind == StepKind.Where)), mutate);
        Harness.Require(found.Count > 0, "the differential did not notice a lambda called twice");
    }

    private static Stmt Doubled(Stmt statement) => statement is EnumerateLoop loop ? loop with { Body = [.. loop.Body.SelectMany(s => s is If ? new[] { s, s } : [s])] } : statement;
}

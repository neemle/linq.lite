using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Emit;

internal static class StagedEmission
{
    private static readonly string[] States = ["value", "null", "throws"];

    private static readonly string[] Shapes =
    [
        "ccc", "AP", "APD", "PAD", "cccccc", "WA", "AWP", "WAWP", "WD", "WWD", "SD", "WSD", "WWWWWAP", "SWSWSAP",
    ];

    private static readonly (string Shape, string Terminal, (int Place, string Text)[] Forms)[] Forms =
    [
        ("cc", "Count", [(1, "(int[])Boxed(states, #)")]),
        ("lcl", "Count", [(1, "Cell"), (2, "Mutate(states, #)"), (3, "Cell")]),
        ("cc", "ElementAt", [(3, "Hashed(states, #)")]),
        ("AP", "Count", [(1, "Hashed(states, #)"), (2, "Hashed(states, #)")]),
    ];

    private sealed record Site(string Shape, string Terminal, (int Place, string Text)[]? Forms = null)
    {
        public bool Packed { get; init; }

        public string Calls => Shape.Replace("W", "").Replace("S", "");

        public int Delegates => Shape.Count(c => c is 'W' or 'S');

        public int Count => Calls.Length + 1 + (Terminal.StartsWith("ElementAt") ? 1 : 0);

        public int States => Count + Delegates;

        public string Wrap(string call) => Terminal switch
        {
            "ToArray" => $"Fold({call})",
            "ToList" => $"({call}).Count",
            _ => call,
        };

        public bool IsList(int place) => place > 0 && place <= Calls.Length && Calls[place - 1] == 'L';

        public bool IsArray(int place) => place == 0 || (place <= Calls.Length && Calls[place - 1] is 'c' or 'l');

        public string Delegate(int index) =>
            (Shape.Where(c => c is 'W' or 'S').ElementAt(index) == 'W' ? "Pred" : "Sel") + $"(states, {Count + index})";

        public string Operand(int place) =>
            Forms?.FirstOrDefault(f => f.Place == place).Text?.Replace("#", place.ToString())
            ?? (IsPlain(place) ? "Plain" : IsList(place) ? "ListOperand" : IsArray(place) ? "Operand" : "Value")
            + $"(states, {place})";

        public bool IsPlain(int place) => Mixed && place > 0 && place <= Calls.Length && Calls[place - 1] == 'l';

        public bool Mixed { get; init; }

        public bool Looped { get; init; }
    }

    public static void EqualsLinq(MetadataReference[] references)
    {
        var found = new List<string>();
        foreach (var site in Sites())
        {
            var (program, packed) = Program(site);
            Harness.Require(!packed, "a staged plan was packed");
            var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
            Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
            Harness.Require(query.Stages.Length + 1 == query.Helpers.Length, "stages differ");
            RequireWithinFive(query);
            var run = Load(query, site, references);
            foreach (var states in Combinations(site.States))
            {
                var expected = run("Linq", states);
                var actual = run("Site", states);
                if (expected == actual || found.Count >= 8) continue;
                found.Add($"{site.Shape} {site.Terminal}, {string.Join("/", states)}: linq {expected} / site {actual}");
            }
        }
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    private static IEnumerable<Site> Sites()
    {
        foreach (var shape in Shapes)
            foreach (var terminal in new[] { "Count", "ElementAt" })
                yield return new Site(shape, terminal);
        foreach (var (shape, terminal, forms) in Forms) yield return new Site(shape, terminal, forms);
    }

    private static void RequireWithinFive(EmittedQuery query) => Harness.Require(
        query.Helpers.OfType<Neemle.CSharpComposer.Model.CsMethod>().All(m => m.Parameters.Count() <= 5),
        "a stage or the helper takes more than five parameters, delegates included");

    private static PlanBuilder Call(PlanBuilder builder, char call, bool plain) => call switch
    {
        'W' => builder.Where(),
        'S' => builder.Select(new ElementType("int")),
        'c' => builder.Concat(new ArraySource(new ElementType("int")), plain),
        'l' => builder.Concat(new ArraySource(new ElementType("int")), true),
        'L' => builder.Concat(new ListSource(new ElementType("int")), false),
        'A' => builder.Append(),
        'P' => builder.Prepend(),
        _ => builder.DefaultIfEmpty(true),
    };

    public static void LongRuns(MetadataReference[] references)
    {
        (int Operands, string Terminal, bool Staged)[] runs =
        [
            (6, "ToArray", false), (9, "ElementAt", true), (30, "ToArray", false), (30, "ElementAt", true),
            (ChainWarning.PlainFrom, "ToArray", false), (2 * ChainWarning.PlainFrom, "ToArray", false),
            (ChainWarning.StagedFrom, "ToArray", true), (2 * ChainWarning.StagedFrom, "ToArray", true),
            (ChainWarning.StagedFrom, "ElementAt", true),
        ];
        foreach (var (operands, terminal, staged) in runs)
        {
            var (program, packed) = Program(new Site(new string('c', operands - 1), terminal), staged, !staged);
            var site = new Site(new string('c', operands - 1), terminal) { Packed = packed };
            var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
            Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
            RequireWithinFive(query);
            var run = Load(query, site, references);
            foreach (var states in AtTheSeams(site))
                Harness.Require(Seen(run("Linq", states), staged) == Seen(run("Site", states), staged),
                    $"a run of {operands} operands, {terminal}, staged {staged}, {Summary(states)}, differs");
        }
    }

    public static void GrowthIsLinear(MetadataReference[] references)
    {
        foreach (var operands in new[] { 200, 400, 1000 })
        {
            var site = new Site(new string('c', operands - 1), "Count") { Looped = true };
            var (program, packed) = Program(site, staged: true, plain: false);
            Harness.Require(!packed, "a staged plan was packed");
            var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
            Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
            RequireWithinFive(query);
            var size = LinqLiteEmitter.RenderHelpers([query], EmitOptions.Default).Length;
            Harness.Require(size <= CharactersPerOperand * operands,
                $"{operands} staged operands generate {size} characters: more than {CharactersPerOperand} each");
            var run = Load(query, site, references);
            foreach (var states in AtTheSeams(site))
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var (linq, library) = (run("Linq", states), run("Site", states));
                var place = $"{operands} operands, {Summary(states)}";
                Harness.Require(linq == library, $"{place}: linq {Trim(linq)} / site {Trim(library)}");
                Harness.Require(watch.Elapsed < RunBudget, $"{place} took {watch.Elapsed.TotalSeconds:F1} s to run");
            }
        }
    }

    public static void ConsumerNamespaceCannotShadow(MetadataReference[] references)
    {
        foreach (var operands in new[] { 3, 40 })
        {
            var site = new Site(new string('c', operands - 1), "Count") { Looped = true };
            var (program, _) = Program(site, staged: true, plain: false);
            var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
            Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
            var run = Load(query, site, references, shadowed: true);
            foreach (var states in AtTheSeams(site))
                Harness.Require(run("Linq", states) == run("Site", states),
                    $"{operands} operands, {Summary(states)}: a method of the consumer took the place of the helper's");
        }
    }

    public static void CallTextGrowsLinearly()
    {
        long Allocated(int steps)
        {
            var chain = Enumerable.Range(0, steps).SelectMany(i =>
                new[] { new ChainStep(i, "int", null), new ChainStep(i, "", "second") }).ToImmutableArray();
            var query = new EmittedQuery(new CsBody(), Cs.Id("Query1"), [], [], []) { Chain = chain };
            var passed = Enumerable.Range(0, steps).Select(i => "x" + i).ToList();
            query.StagedCall("global::LinqLiteGenerated.Query1", passed, steps);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var text = query.StagedCall("global::LinqLiteGenerated.Query1", passed, steps);
            GC.KeepAlive(text);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        var (small, large) = (Allocated(512), Allocated(2048));
        Harness.Require(large <= 6 * small, $"four times the stages allocated {large} bytes, against {small}");
    }

    private const int CharactersPerOperand = 4000;

    private static readonly TimeSpan RunBudget = TimeSpan.FromSeconds(2);

    public static void EmptyRunAllocatesNoMore(MetadataReference[] references)
    {
        foreach (var operands in new[] { 6, 30, ChainWarning.PlainFrom })
        {
            var shape = new string('c', operands - 1);
            var (program, packed) = Program(new Site(shape, "Count"), staged: false, plain: true);
            var site = new Site(shape, "Count") { Packed = packed };
            var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
            var run = Load(query, site, references);
            foreach (var state in new[] { "empty", "value" })
            {
                string[] states = [.. Enumerable.Repeat(state, site.States)];
                var (linq, library) = (long.Parse(run("LinqBytes", states)), long.Parse(run("SiteBytes", states)));
                var found = $"{operands} {state} operands: {library} bytes against {linq} of System.Linq";
                Harness.Require(library <= linq, found);
            }
        }
    }

    private static readonly string[] Terminals =
        ["Count", "ToArray", "ToList", "First", "Last", "ElementAtOrDefault"];

    public static void StagedChainAllocatesNoMore(MetadataReference[] references)
    {
        foreach (var operands in new[] { 9, 12, 100, 400 })
        {
            var mixed = string.Concat(Enumerable.Repeat("cl", operands / 2));
            var lists = string.Concat(Enumerable.Repeat("cL", operands / 2));
            foreach (var shape in new[] { new string('c', operands - 1), mixed, lists })
                foreach (var terminal in Terminals)
                {
                    var site = new Site(shape, terminal) { Mixed = shape == mixed };
                    var (program, packed) = Program(site, staged: true, plain: false);
                    var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
                    var run = Load(query, site with { Packed = packed }, references);
                    foreach (var every in new[] { 0, 1000, 6, 4, 3, 2, 1 })
                    {
                        string[] states = [.. Enumerable.Range(0, site.States)
                            .Select(i => (every == 1000 && i == 0) || (every < 1000 && every != 0 && i % every == 0)
                                ? "value" : "empty")];
                        var linq = long.Parse(run("LinqBytes", states));
                        var library = long.Parse(run("SiteBytes", states));
                        Harness.Require(library <= linq, $"{shape.Length + 1} operands, "
                            + $"{terminal}, one non-empty in {every}: {library} bytes against {linq} of System.Linq");
                    }
                }
        }
    }

    private static string[] MixedShapes()
    {
        var calls = ChainWarning.StagedFrom + 16;
        var effectful = calls / 2;
        var plain = calls - effectful;
        var spread = string.Concat(Enumerable.Repeat("l" + new string('l', plain / effectful - 1) + "c", effectful))
            + new string('l', plain % effectful);
        return
        [
            new string('c', effectful) + new string('l', plain), new string('l', plain) + new string('c', effectful),
            new string('l', plain / 2) + new string('c', effectful) + new string('l', plain - plain / 2), spread,
        ];
    }

    public static void MixedRuns(MetadataReference[] references)
    {
        foreach (var shape in MixedShapes())
            foreach (var terminal in new[] { "ToArray", "ElementAt" })
            {
                var site = new Site(shape, terminal) { Mixed = true };
                var (program, packed) = Program(site, staged: true, plain: false);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
                var text = LinqLiteEmitter.RenderHelpers([query], EmitOptions.Default);
                var effectfulCount = shape.Count(c => c == 'c');
                Console.WriteLine($"STAGED-MIXED {terminal} {effectfulCount} effectful, {shape.Length} calls: "
                    + $"{program.Stages.Length} stages, {text.Length} characters, {watch.ElapsedMilliseconds} ms");
                RequireWithinFive(query);
                var run = Load(query, site, references);
                foreach (var states in AtEveryPlace(site))
                {
                    var (linq, library) = (run("Linq", states), run("Site", states));
                    var place = $"{shape.Length} calls, {terminal}, {Summary(states)}";
                    Harness.Require(linq == library, $"{place}: linq {Trim(linq)} / site {Trim(library)}");
                }
            }
    }

    private static IEnumerable<string[]> AtEveryPlace(Site site)
    {
        string[] Fail(string state, int place) =>
            [.. Enumerable.Range(0, site.States).Select(i => i == place ? state : "value")];
        yield return Fail("value", 0);
        foreach (var place in new[] { 1, 2, site.Count / 2, site.Count - 3, site.Count - 2 })
            foreach (var state in new[] { "throws", "null" })
                yield return Fail(state, place);
    }

    private static IEnumerable<string[]> AtTheSeams(Site site)
    {
        string[] Where(string state, params int[] places) =>
            [.. Enumerable.Range(0, site.States).Select(i => places.Contains(i) ? state : "value")];
        yield return Where("value");
        yield return Where("throws", site.Count / 2);
        yield return Where("null", site.Count - 2);
        yield return Where("throws", site.Count - 1, 1);
    }

    private static string Seen(string outcome, bool staged) => staged ? outcome : outcome[(outcome.IndexOf('|') + 1)..];

    private static string Trim(string outcome) =>
        outcome.Length > 200 ? outcome[..100] + "..." + outcome[^100..] : outcome;

    private static string Summary(string[] states) =>
        string.Join(",", states.Select((state, index) => (state, index)).Where(x => x.state != "value")
            .Select(x => x.state + x.index));

    private static (Program Program, bool Packed) Program(Site site, bool staged = true, bool plain = false)
    {
        var builder = PlanBuilder.From(new ArraySource(new ElementType("int")));
        foreach (var call in site.Shape) _ = Call(builder, call, plain);
        var plan = Terminal(builder, site.Terminal) with { Staged = staged };
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, "the site " + site.Shape + " was not compiled");
        return (((Compiled)outcome).Program, PackedRun.Applies(plan));
    }

    private static QueryPlan Terminal(PlanBuilder builder, string terminal) => terminal switch
    {
        "Count" => builder.Count(),
        "ToArray" => builder.ToArray(),
        "ToList" => builder.ToList(),
        "First" => builder.First(orDefault: true),
        "Last" => builder.Last(orDefault: true),
        "ElementAtOrDefault" => builder.ElementAt(orDefault: true),
        _ => builder.ElementAt(),
    };

    private static IEnumerable<string[]> Combinations(int count)
    {
        IEnumerable<string[]> all = [[]];
        for (var i = 0; i < count; i++) all = all.SelectMany(s => States.Select(x => (string[])[.. s, x]));
        return all;
    }

    private static string Nest(EmittedQuery query, Site site)
    {
        var operands = Enumerable.Range(0, site.Count).Select(site.Operand).ToList();
        var delegates = Enumerable.Range(0, site.Delegates).Select(site.Delegate);
        var parts = site.Calls.Length + 1;
        var array = PackedRun.Text("int", operands.Take(parts));
        var passed = (site.Packed ? [array, .. operands.Skip(parts)] : operands).Concat(delegates).ToList();
        var count = site.Packed ? 1 + site.Count - parts : site.Count;
        var callee = "global::" + LinqLiteEmitter.HelperClassName + ".Query1";
        return site.Wrap(query.StagedCall(callee, passed, count));
    }

    private static string Oracle(Site site)
    {
        if (site.Looped) return LoopedOracle(site);
        var chain = "Operand(states, 0)!";
        var (place, predicate) = (1, 0);
        foreach (var call in site.Shape)
            chain += call switch
            {
                'W' => $".Where({site.Delegate(predicate++)})",
                'S' => $".Select({site.Delegate(predicate++)})",
                'c' or 'l' or 'L' => $".Concat({site.Operand(place++)})",
                'A' => $".Append({site.Operand(place++)})",
                'P' => $".Prepend({site.Operand(place++)})",
                _ => $".DefaultIfEmpty({site.Operand(place++)})",
            };
        return site.Terminal switch
        {
            "Count" => chain + ".Count()",
            "ToArray" => $"Fold({chain}.ToArray())",
            "ToList" => $"{chain}.ToList().Count",
            "First" => chain + ".FirstOrDefault()",
            "Last" => chain + ".LastOrDefault()",
            "ElementAtOrDefault" => chain + $".ElementAtOrDefault({site.Operand(site.Count - 1)})",
            _ => chain + $".ElementAt({site.Operand(site.Count - 1)})",
        };
    }

    private static string LoopedOracle(Site site) =>
        "{ System.Collections.Generic.IEnumerable<int> chain = Operand(states, 0)!; "
        + $"for (var place = 1; place < {site.Count}; place++) chain = chain.Concat(Operand(states, place)!); "
        + "return chain.Count(); }";

    private const string Entry = """
        public static class Entry
        {
            private static readonly System.Collections.Generic.List<string> Trace = new();

            private static int[]? Operand(string[] states, int place)
            {
                Trace.Add("operand" + place);
                if (states[place] == "throws") throw new System.InvalidCastException();
                if (states[place] == "empty") return System.Array.Empty<int>();
                return states[place] == "null" ? null : new[] { place };
            }

            private static System.Collections.Generic.List<int>? ListOperand(string[] states, int place)
            {
                Trace.Add("operand" + place);
                if (states[place] == "throws") throw new System.InvalidCastException();
                if (states[place] == "null") return null;
                return states[place] == "empty" ? new() : new() { place };
            }

            private static int Value(string[] states, int place)
            {
                Trace.Add("operand" + place);
                return states[place] == "throws" ? throw new System.InvalidCastException() : place;
            }

            private static System.Func<int, bool>? Pred(string[] states, int place) =>
                states[place] == "null" ? null : x => true;

            private static System.Func<int, int>? Sel(string[] states, int place) =>
                states[place] == "null" ? null : x => x;

            private static int[]? Plain(string[] states, int place) =>
                states[place] == "null" ? null : states[place] == "empty" ? System.Array.Empty<int>() : new[] { place };

            private static int[] Cell = new[] { -1 };

            private static object? Boxed(string[] states, int place)
            {
                Trace.Add("operand" + place);
                return states[place] == "throws" ? "not an array" : states[place] == "null" ? null : new[] { place };
            }

            private static int[] Mutate(string[] states, int place)
            {
                Trace.Add("operand" + place);
                Cell = new[] { place };
                return Cell;
            }

            private static int Hashed(string[] states, int place) =>
                new System.Collections.Generic.HashSet<int> { Value(states, place) }.Count;

            private static long Bytes(System.Func<int> run)
            {
                run();
                Trace.Clear();
                var least = long.MaxValue;
                for (var batch = 0; batch < 3; batch++)
                {
                    var before = System.GC.GetAllocatedBytesForCurrentThread();
                    for (var i = 0; i < 300; i++)
                    {
                        run();
                        Trace.Clear();
                    }
                    least = System.Math.Min(least, System.GC.GetAllocatedBytesForCurrentThread() - before);
                }
                return least / 300;
            }

            private static int Fold(int[] array) => array.Aggregate(17, (hash, x) => hash * 31 + x);

            private static string Outcome(System.Func<int> run)
            {
                Trace.Clear();
                Cell = new[] { -1 };
                string answer;
                try { answer = run().ToString(); }
                catch (System.ArgumentNullException e) { answer = "ArgumentNullException:" + e.ParamName; }
                catch (System.Exception e) { answer = e.GetType().Name; }
                return string.Join(" ", Trace) + "|" + answer;
            }

        """;

    private const string Shadows = """
        namespace Consumer
        {
            internal static class Shadows
            {
                internal static Neemle.LinqLite.StageValues Put<T>(this Neemle.LinqLite.StageValues s, int i, T v) => s;

                internal static Neemle.LinqLite.StageValues NotNull(
                    this Neemle.LinqLite.StageValues s, int i, string n) => s;

                internal static T Get<T>(this Neemle.LinqLite.StageValues s, int i) => default!;

                internal static object[] Query1Stage1(this object[] s) => s;

                internal static object[] Query1Stage2(this object[] s) => s;

                internal static int Query1(this object[] s) => -1;
            }
        }

        """;

    private static Func<string, string[], string> Load(
        EmittedQuery query, Site site, MetadataReference[] references, bool shadowed = false)
    {
        var helpers = LinqLiteEmitter.RenderHelpers([query], EmitOptions.Default);
        var body = Entry
            + $"    public static string Linq(string[] states) => Outcome(() => {Oracle(site)});\n"
            + $"    public static string Site(string[] states) => Outcome(() => {Nest(query, site)});\n"
            + $"    public static string LinqBytes(string[] states) => Bytes(() => {Oracle(site)}).ToString();\n"
            + $"    public static string SiteBytes(string[] states) => Bytes(() => {Nest(query, site)}).ToString();\n"
            + "}\n";
        var source = "using System.Linq;\n" + helpers
            + (shadowed ? Shadows + "namespace Consumer\n{\n" + body + "}\n" : body);
        var options = new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);
        var compilation = CSharpCompilation.Create("staged", [CSharpSyntaxTree.ParseText(source)], references, options);
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        var errors = emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(6);
        Harness.Require(emitted.Success, string.Join(Environment.NewLine, errors) + Environment.NewLine + source);
        var entry = Assembly.Load(image.ToArray()).GetType(shadowed ? "Consumer.Entry" : "Entry")!;
        return (name, states) => (string)entry.GetMethod(name)!.Invoke(null, [states])!;
    }
}

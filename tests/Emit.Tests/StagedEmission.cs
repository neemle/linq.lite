using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Emit;

internal static class StagedEmission
{
    private static readonly string[] States = ["value", "null", "throws"];

    private static readonly string[] Shapes = ["ccc", "AP", "APD", "PAD", "cccccc"];

    private sealed record Site(string Shape, string Terminal)
    {
        public int Count => Shape.Length + 1 + (Terminal == "ElementAt" ? 1 : 0);

        public string Wrap(string call) => Terminal == "ToArray" ? $"Fold({call})" : call;

        public bool IsArray(int place) => place == 0 || (place <= Shape.Length && Shape[place - 1] == 'c');

        public string Operand(int place) => (IsArray(place) ? "Operand" : "Value") + $"(states, {place})";
    }

    public static void EqualsLinq(MetadataReference[] references)
    {
        var found = new List<string>();
        foreach (var shape in Shapes)
            foreach (var terminal in new[] { "Count", "ElementAt" })
            {
                var site = new Site(shape, terminal);
                var program = Program(site);
                var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
                Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
                var stages = program.Stages.Length;
                Harness.Require(query.Stages.Length == stages && query.Helpers.Length == stages + 1, "stages differ");
                var run = Load(query, site, references);
                foreach (var states in Combinations(site.Count))
                {
                    var expected = run("Linq", states);
                    var actual = run("Site", states);
                    if (expected == actual || found.Count >= 8) continue;
                    found.Add($"{shape} {terminal}, {string.Join("/", states)}: linq {expected} / site {actual}");
                }
            }
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    private static PlanBuilder Call(PlanBuilder builder, char call, bool plain) => call switch
    {
        'c' => builder.Concat(new ArraySource(new ElementType("int")), plain),
        'A' => builder.Append(),
        'P' => builder.Prepend(),
        _ => builder.DefaultIfEmpty(true),
    };

    public static void AtTheBound(MetadataReference[] references)
    {
        (int Operands, string Terminal)[] runs =
            [(6, "ToArray"), (9, "ElementAt"), (30, "ToArray"), (30, "ElementAt"), (ConcatLimit.Most - 1, "ToArray")];
        foreach (var (operands, terminal) in runs)
        {
            var site = new Site(new string('c', operands - 1), terminal);
            var program = Program(site, staged: terminal == "ElementAt", plain: true);
            var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
            Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
            var run = Load(query, site, references);
            string[] states = [.. Enumerable.Repeat("value", site.Count)];
            var same = run("Linq", states) == run("Site", states);
            Harness.Require(same, $"a run of {operands} operands, {terminal}, differs");
        }
        var builder = PlanBuilder.From(new ArraySource(new ElementType("int")));
        for (var i = 0; i < ConcatLimit.Most; i++) builder.Concat(new ArraySource(new ElementType("int")));
        var beyond = SiteCompiler.Compile(builder.ToArray());
        Harness.Require(beyond is OutOfScope { Why: ConcatLimit.Reason }, "a run beyond the bound was not declined");
    }


    public static void BoundIsTheBlockBudget()
    {
        var bound = ConcatLimit.Most - 1;
        var atBound = Blocks(bound);
        var perOperand = (atBound - Blocks(bound / 2)) / (bound - bound / 2);
        Harness.Require(atBound <= BlockBudget, "the run at the bound is over the block budget of the JIT");
        var doubled = atBound + perOperand * ConcatLimit.Most;
        Harness.Require(doubled > BlockBudget, "the bound leaves room for a run twice as long");
    }

    private const int BlockBudget = 2000;

    private static int Blocks(int operands)
    {
        var site = new Site(new string('c', operands - 1), "ToArray");
        var query = LinqLiteEmitter.BuildHelper(Program(site, false, true), "Query1", EmitOptions.Default);
        var text = LinqLiteEmitter.RenderHelpers([query], EmitOptions.Default);
        return 3 * Regex.Matches(text, @"\bif \(").Count + 2 * Regex.Matches(text, @"\bwhile \(").Count;
    }

    private static Program Program(Site site, bool staged = true, bool plain = false)
    {
        var builder = PlanBuilder.From(new ArraySource(new ElementType("int")));
        foreach (var call in site.Shape) _ = Call(builder, call, plain);
        var plan = Terminal(builder, site.Terminal) with { Staged = staged };
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, "the site " + site.Shape + " was not compiled");
        return ((Compiled)outcome).Program;
    }

    private static QueryPlan Terminal(PlanBuilder builder, string terminal) => terminal switch
    {
        "Count" => builder.Count(),
        "ToArray" => builder.ToArray(),
        _ => builder.ElementAt(),
    };

    private static IEnumerable<string[]> Combinations(int count)
    {
        IEnumerable<string[]> all = [[]];
        for (var i = 0; i < count; i++) all = all.SelectMany(s => States.Select(x => (string[])[.. s, x]));
        return all;
    }

    private static string Join(string state, string arguments) =>
        string.Join(", ", new[] { state, arguments }.Where(p => p.Length > 0));

    private static string Nest(EmittedQuery query, Site site)
    {
        string Arguments(int from, int to) => string.Join(", ", Enumerable.Range(from, to - from).Select(site.Operand));
        var consumed = 0;
        var state = "";
        foreach (var stage in query.Stages)
        {
            state = stage.Callee + "(" + Join(state, Arguments(consumed, stage.Parameters)) + ")";
            consumed = stage.Parameters;
        }
        var callee = "global::" + LinqLiteEmitter.HelperClassName + ".Query1";
        return site.Wrap(callee + "(" + Join(state, Arguments(consumed, site.Count)) + ")");
    }

    private static string Oracle(Site site)
    {
        var chain = "Operand(states, 0)!";
        for (var i = 1; i <= site.Shape.Length; i++)
            chain += site.Shape[i - 1] switch
            {
                'c' => $".Concat({site.Operand(i)})",
                'A' => $".Append({site.Operand(i)})",
                'P' => $".Prepend({site.Operand(i)})",
                _ => $".DefaultIfEmpty({site.Operand(i)})",
            };
        return site.Terminal switch
        {
            "Count" => chain + ".Count()",
            "ToArray" => $"Fold({chain}.ToArray())",
            _ => chain + $".ElementAt({site.Operand(site.Count - 1)})",
        };
    }

    private const string Entry = """
        public static class Entry
        {
            private static readonly System.Collections.Generic.List<string> Trace = new();

            private static int[]? Operand(string[] states, int place)
            {
                Trace.Add("operand" + place);
                if (states[place] == "throws") throw new System.InvalidCastException();
                return states[place] == "null" ? null : new[] { place };
            }

            private static int Value(string[] states, int place)
            {
                Trace.Add("operand" + place);
                return states[place] == "throws" ? throw new System.InvalidCastException() : place;
            }

            private static int Fold(int[] array) => array.Aggregate(17, (hash, x) => hash * 31 + x);

            private static string Outcome(System.Func<int> run)
            {
                Trace.Clear();
                string answer;
                try { answer = run().ToString(); }
                catch (System.ArgumentNullException e) { answer = "ArgumentNullException:" + e.ParamName; }
                catch (System.Exception e) { answer = e.GetType().Name; }
                return string.Join(" ", Trace) + "|" + answer;
            }

        """;

    private static Func<string, string[], string> Load(EmittedQuery query, Site site, MetadataReference[] references)
    {
        var helpers = LinqLiteEmitter.RenderHelpers([query], EmitOptions.Default);
        var source = "using System.Linq;\n" + helpers + Entry
            + $"    public static string Linq(string[] states) => Outcome(() => {Oracle(site)});\n"
            + $"    public static string Site(string[] states) => Outcome(() => {Nest(query, site)});\n}}\n";
        var options = new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);
        var compilation = CSharpCompilation.Create("staged", [CSharpSyntaxTree.ParseText(source)], references, options);
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        var errors = emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(6);
        Harness.Require(emitted.Success, string.Join(Environment.NewLine, errors) + Environment.NewLine + source);
        var entry = Assembly.Load(image.ToArray()).GetType("Entry")!;
        return (name, states) => (string)entry.GetMethod(name)!.Invoke(null, [states])!;
    }
}

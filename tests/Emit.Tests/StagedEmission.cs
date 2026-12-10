using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Emit;

// Rule R1 of the S3 note (docs/design-stage-composition.md, 10.3c) at the emission boundary: the stage methods the emitter writes are compiled with Roslyn, called as the front nests them, and run with operands that log, are null or throw; the trace and the outcome
// are those of the same chain written with System.Linq.
internal static class StagedEmission
{
    private static readonly string[] States = ["value", "null", "throws"];

    // The calls behind the source: c Concat of an array, A Append, P Prepend, D DefaultIfEmpty with a value; the terminal is Count or ElementAt with an index that is an operand too.
    private static readonly string[] Shapes = ["ccc", "AP", "APD", "PAD"];

    public static void EqualsLinq(MetadataReference[] references)
    {
        var found = new List<string>();
        foreach (var shape in Shapes)
            foreach (var terminal in new[] { "Count", "ElementAt" })
            {
                var program = Program(shape, terminal);
                var query = LinqLiteEmitter.BuildHelper(program, "Query1", EmitOptions.Default);
                Harness.Require(query.Succeeded, string.Join("; ", query.Diagnostics.Select(d => d.Message)));
                Harness.Require(query.Stages.Length == program.Stages.Length && query.Helpers.Length == program.Stages.Length + 1, "the stage methods are not the stages of the program");
                var kinds = "a" + string.Concat(shape.Select(c => c == 'c' ? 'a' : 'v')) + (terminal == "ElementAt" ? "v" : "");
                var run = Load(query, shape, terminal, references);
                foreach (var states in Combinations(kinds.Length))
                {
                    var expected = run("Linq", states);
                    var actual = run("Site", states);
                    if (expected != actual && found.Count < 8) found.Add($"{shape} {terminal}, {string.Join("/", states)}: linq {expected} / site {actual}");
                }
            }
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    private static Program Program(string shape, string terminal)
    {
        var element = new ElementType("int");
        var builder = PlanBuilder.From(new ArraySource(element));
        foreach (var call in shape)
            _ = call switch { 'c' => builder.Concat(new ArraySource(element)), 'A' => builder.Append(), 'P' => builder.Prepend(), _ => builder.DefaultIfEmpty(true) };
        var plan = (terminal == "Count" ? builder.Count() : builder.ElementAt()) with { Staged = true };
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, "the site " + shape + " was not compiled");
        return ((Compiled)outcome).Program;
    }

    private static IEnumerable<string[]> Combinations(int count)
    {
        IEnumerable<string[]> all = [[]];
        for (var i = 0; i < count; i++) all = all.SelectMany(s => States.Select(x => (string[])[.. s, x]));
        return all;
    }

    private static string Nest(EmittedQuery query, string shape, string terminal)
    {
        var count = shape.Length + 1 + (terminal == "ElementAt" ? 1 : 0);
        string Operand(int i) => i == 0 || (i <= shape.Length && shape[i - 1] == 'c') ? $"Operand(states, {i})" : $"Value(states, {i})";
        string Arguments(int from, int to) => string.Join(", ", Enumerable.Range(from, to - from).Select(Operand));
        var consumed = 0;
        var state = "";
        foreach (var stage in query.Stages)
        {
            state = stage.Callee + "(" + string.Join(", ", new[] { state, Arguments(consumed, stage.Parameters) }.Where(p => p.Length > 0)) + ")";
            consumed = stage.Parameters;
        }
        var callee = "global::" + LinqLiteEmitter.HelperClassName + ".Query1";
        return callee + "(" + string.Join(", ", new[] { state, Arguments(consumed, count) }.Where(p => p.Length > 0)) + ")";
    }

    private static string Oracle(string shape, string terminal)
    {
        var chain = "Operand(states, 0)!";
        for (var i = 1; i <= shape.Length; i++)
            chain += shape[i - 1] switch
            {
                'c' => $".Concat(Operand(states, {i}))",
                'A' => $".Append(Value(states, {i}))",
                'P' => $".Prepend(Value(states, {i}))",
                _ => $".DefaultIfEmpty(Value(states, {i}))",
            };
        return chain + (terminal == "Count" ? ".Count()" : $".ElementAt(Value(states, {shape.Length + 1}))");
    }

    private static Func<string, string[], string> Load(EmittedQuery query, string shape, string terminal, MetadataReference[] references)
    {
        var helpers = LinqLiteEmitter.RenderHelpers([query], EmitOptions.Default);
        var source = "using System.Linq;\n" + helpers + $$"""

            public static class Entry
            {
                private static readonly System.Collections.Generic.List<string> Trace = new();

                private static int[]? Operand(string[] states, int place)
                {
                    Trace.Add("operand" + place);
                    return states[place] == "throws" ? throw new System.InvalidCastException() : states[place] == "null" ? null : new[] { place };
                }

                private static int Value(string[] states, int place)
                {
                    Trace.Add("operand" + place);
                    return states[place] == "throws" ? throw new System.InvalidCastException() : place;
                }

                private static string Outcome(System.Func<int> run)
                {
                    Trace.Clear();
                    string answer;
                    try { answer = run().ToString(); }
                    catch (System.ArgumentNullException e) { answer = "ArgumentNullException:" + e.ParamName; }
                    catch (System.Exception e) { answer = e.GetType().Name; }
                    return string.Join(" ", Trace) + "|" + answer;
                }

                public static string Linq(string[] states) => Outcome(() => {{Oracle(shape, terminal)}});

                public static string Site(string[] states) => Outcome(() => {{Nest(query, shape, terminal)}});
            }
            """;
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create("staged", [tree], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        Harness.Require(emitted.Success, string.Join(Environment.NewLine, emitted.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(6)) + Environment.NewLine + source);
        var entry = System.Reflection.Assembly.Load(image.ToArray()).GetType("Entry")!;
        return (name, states) => (string)entry.GetMethod(name)!.Invoke(null, [states])!;
    }
}

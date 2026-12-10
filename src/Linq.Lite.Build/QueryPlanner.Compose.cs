using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Emit;

// The composition root of the stage-composition pipeline (docs/design-stage-composition.md, 10.1): the one place where the Roslyn front, the rules of Core and the emitter meet. A site whose chain is registered is read into a plan from the original syntax and
// model of its root, composed by the rules from the BCL's own iterator classes and lowered to a helper; every other site, and every site the rules decline, goes on through the old planner unchanged.
internal static partial class QueryPlanner
{
    // Switched off by the rewrite loop to plan a site again with the old planner when the composed helper did not bind (the compiled count must not fall).
    [ThreadStatic] private static bool composeOff;

    internal static bool Compose { get => !composeOff; set => composeOff = !value; }

    /// <summary>The BCL class chain of the site last read, whatever the outcome (the report field `bclChain`); null when no chain was read.</summary>
    [ThreadStatic] internal static string? ChainField;

    /// <summary>The site was answered by the composition (the report field `emission`: composed, or text for the old planner's string emission).</summary>
    [ThreadStatic] internal static bool Composed;

    internal static string Emission => Composed ? "composed" : "text";

    // What the run cost, for the EMIT-COST line that the composition roots print: the sites composed, the seconds spent composing and lowering and rendering their helpers, the sites the rules declined, the sites whose composed helper
    // did not bind and went back to the old planner, and the emitter failures (a defect, never a fallback).
    internal static int ComposedSites, DeclinedSites, ComposeFallbacks, ComposeFailures;
    internal static long ComposeTicks;

    internal static string CostLine() =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"EMIT-COST sites={ComposedSites} seconds={TimeSpan.FromTicks(ComposeTicks).TotalSeconds:F2} declined={DeclinedSites} fallbacks={ComposeFallbacks} failures={ComposeFailures}");

    /// <summary>Starts the planning of a site: the lambda counts, and what the report says about how it was answered.</summary>
    internal static void BeginSite(bool keepChain = false)
    {
        ResetLambdaStrategy();
        Composed = false;
        if (!keepChain) ChainField = null;
    }

    private static bool TryCompose(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "";
        if (composeOff || castTyped != null || castUntyped != null || sampling != null || transparentShuffle != null || sourceTypeOverride != null) return false;
        var clock = Stopwatch.StartNew();
        try { return ComposeSite(root, model, id, out replacement, out helper, out reason); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // The emitter refused a program the rules made, or Composer refused its lowering: a defect that the tests and the corpus must show, never a reason to lose the site (the old planner takes it).
            ComposeFailures++;
            Console.Error.WriteLine($"warning LL9003: the composition failed for {root.GetLocation().GetLineSpan()}: {ex.GetType().Name}: {ex.Message}");
            replacement = null; helper = null;
            return false;
        }
        finally { ComposeTicks += clock.Elapsed.Ticks; }
    }

    private static bool ComposeSite(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "";
        var options = new ReadOptions(InlineLambdas, node => Overrides != null && Overrides.TryGetValue(node, out var text) ? text : null);
        if (!TryRead(root, model, id, options, out var read) || read.Set.Units.Length != 1) return false;
        var unit = read.Set.Outer;
        var outcome = SiteCompiler.Compile(unit.Plan);
        ChainField = outcome.Evidence.ChainText;
        if (outcome is not Compiled compiled) { DeclinedSites++; return false; }
        // A support type of the Runtime that the program calls must be there to call: a consumer that does not reference it keeps the old planner's text emission for these sites.
        if (compiled.Program.Requires.Any(kind => model.Compilation.GetTypeByMetadataName(kind.FullName) == null)) { DeclinedSites++; return false; }
        var emit = EmitOptions.Default with { Checked = model.Compilation.Options is CSharpCompilationOptions { CheckOverflow: true } };
        var emitted = LinqLiteEmitter.BuildHelper(compiled.Program, "Query" + id, emit);
        if (!emitted.Succeeded) { ComposeFailures++; Console.Error.WriteLine($"warning LL9003: the emitter did not write the site {root.GetLocation().GetLineSpan()}: {string.Join("; ", emitted.Diagnostics.Select(d => d.Message))}"); return false; }
        // An elided program takes the source and the captured values and nothing else (the vector elision has no lambda, so none is counted); the other programs take every argument the front listed.
        var passed = compiled.IsElided ? unit.Arguments.Take(1).Concat(compiled.ElidedCaptures.Select(name => (CallArgument)new TextArgument(name))).ToList() : unit.Arguments.ToList();
        if (passed.Any(a => a is not TextArgument)) return false;
        helper = LinqLiteEmitter.RenderMembers(emitted, emit);
        var callee = $"global::LinqLiteGenerated.Query{id}";
        var count = compiled.Program.Parameters.Length;
        replacement = SyntaxFactory.ParseExpression(StagedCall(emitted, callee, passed, count));
        if (!compiled.IsElided)
            foreach (var slot in unit.Plan.Operators.Select(o => o switch { WhereOp w => w.Predicate, SelectOp s => s.Selector, _ => null }).Concat(TerminalSlots.Of(unit.Plan.Terminal).Select(t => t.Slot)).OfType<LambdaSlot>())
            {
                CountLambdaArgument();
                if (slot.Inline != null) CountLambdaInlined();
            }
        reason = $"composed from the BCL iterator classes: {outcome.Evidence.ChainText}; {string.Join("; ", outcome.Evidence.Rungs)}" + (outcome.Evidence.Elisions.Length > 0 ? "; " + string.Join("; ", outcome.Evidence.Elisions) : "");
        Composed = true;
        ComposedSites++;
        return true;
    }

    private static bool TryRead(
        InvocationExpressionSyntax root, SemanticModel model, int id, ReadOptions options,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out PlanRead? read)
    {
        var planned = PlanReader.Read(root, model, new SiteId(id), options);
        read = planned as PlanRead;
        if (planned is not PlanOutOfScope { Why: ConcatLimit.Reason }) return planned is PlanRead;
        var place = root.GetLocation().GetLineSpan();
        Console.Error.WriteLine($"warning LL1011: {place}: {ConcatLimit.Reason}; the site is left to the old planner");
        return false;
    }

    private static string StagedCall(
        EmittedQuery emitted, string callee, IReadOnlyList<CallArgument> passed, int parameters)
    {
        var texts = passed.Select(a => ((TextArgument)a).Text).ToList();
        var delegates = texts.Skip(parameters).ToList();
        string? state = null;
        var (from, taken) = (0, 0);
        foreach (var stage in emitted.Stages)
        {
            var operands = texts.Skip(from).Take(stage.Parameters - from);
            var added = operands.Concat(delegates.Skip(taken).Take(stage.Delegates - taken));
            state = $"{stage.Callee}({string.Join(", ", (state == null ? [] : new[] { state }).Concat(added))})";
            (from, taken) = (stage.Parameters, stage.Delegates);
        }
        var rest = texts.Skip(from).Take(parameters - from).Concat(delegates.Skip(taken));
        return $"{callee}({string.Join(", ", (state == null ? [] : new[] { state }).Concat(rest))})";
    }
}

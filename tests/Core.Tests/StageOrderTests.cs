using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

internal static class StageOrderTests
{
    private static readonly string[] States = ["value", "null", "throws"];

    public static void EqualsLinq()
    {
        var found = new List<string>();
        foreach (var lead in new[] { false })
            foreach (var operands in new[] { 2, 3, 4, 7 })
                foreach (var terminal in new[] { "Count", "ElementAt" })
                {
                    var program = Compiled(lead, operands, terminal);
                    foreach (var states in Combinations(operands + (terminal == "ElementAt" ? 1 : 0)))
                    {
                        var expected = Linq(lead, operands, terminal, states);
                        var actual = Staged(program, terminal, states);
                        if (expected == actual || found.Count >= 8) continue;
                        var site = $"lead {lead}, {operands} operands, {terminal}, {string.Join("/", states)}";
                        found.Add($"{site}: linq {expected} / program {actual}");
                    }
                }
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    private static IEnumerable<string[]> Combinations(int count)
    {
        IEnumerable<string[]> all = [[]];
        for (var i = 0; i < count; i++) all = all.SelectMany(s => States.Select(x => (string[])[.. s, x]));
        return all;
    }

    private static Operator Inlined(Operator op) =>
        op is WhereOp w ? w with { Predicate = w.Predicate with { Inline = new TextFragment("x") } } : op;

    private static Program Compiled(bool lead, int operands, string terminal)
    {
        var element = new ElementType("int");
        var builder = PlanBuilder.From(new ArraySource(element));
        if (lead) builder.Where();
        for (var i = 1; i < operands; i++) builder.Concat(new ArraySource(element));
        var plan = terminal == "Count" ? builder.Count() : builder.ElementAt();
        plan = plan with { Staged = true, Operators = [.. plan.Operators.Select(Inlined)] };
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, "the site was not compiled: " + outcome.GetType().Name);
        var program = ((Compiled)outcome).Program;
        RequireWithinFive(program);
        return program;
    }

    internal static void PlainOperandsJoinTheStage()
    {
        var element = new ElementType("int");
        var builder = PlanBuilder.From(new ArraySource(element));
        for (var i = 1; i < 30; i++) builder.Concat(new ArraySource(element), plain: true);
        var outcome = SiteCompiler.Compile(builder.ElementAt() with { Staged = true });
        Harness.Require(outcome is Compiled, "the site was not compiled");
        var program = ((Compiled)outcome).Program;
        RequireWithinFive(program);
        Harness.Require(program.Stages.Length <= 8, $"{program.Stages.Length} stages for operands that need none");
    }

    internal static void DelegateBeforeOperand()
    {
        var plan = PlanBuilder.From(new ArraySource(new ElementType("int"))).Where().Append().Count();
        var staged = SiteCompiler.Compile(plan with { Staged = true });
        Harness.Require(staged is OutOfScope, "a delegate checked before the operand behind it was composed");
        var plain = SiteCompiler.Compile(plan with { Staged = false });
        Harness.Require(plain is Compiled, "the same chain without an operand to order was declined");
    }

    internal static void RequireWithinFive(Program program)
    {
        var from = 0;
        foreach (var stage in program.Stages.Append(new ProgramStage(program.Parameters.Length, 0)))
        {
            var taken = stage.Parameters - from + (from == 0 ? 0 : 1);
            Harness.Require(taken <= 5, "a stage takes more than five parameters");
            from = stage.Parameters;
        }
    }

    private static Differential.Outcome Linq(bool lead, int operands, string terminal, string[] states)
    {
        var trace = new List<string>();
        int[] Take(int place)
        {
            trace.Add("operand" + place);
            return states[place] switch { "null" => null!, "throws" => throw new InvalidCastException(), _ => [place] };
        }
        int Index()
        {
            trace.Add("operand" + operands);
            return states[operands] == "throws" ? throw new InvalidCastException() : 0;
        }
        return RulesDifferential.Answer(() =>
        {
            IEnumerable<int> chain = Take(0);
            if (lead) chain = chain.Where(x => { trace.Add("p" + x); return true; });
            for (var i = 1; i < operands; i++) chain = chain.Concat(Take(i));
            return terminal == "Count" ? chain.Count() : chain.ElementAt(Index());
        }, trace);
    }

    private static Differential.Outcome Staged(Program program, string terminal, string[] states)
    {
        var trace = new List<string>();
        var arguments = new object?[states.Length];
        var run = new Interpreter(program, arguments, (_, a) => { trace.Add("p" + a[0]); return true; });
        var next = 0;
        void Evaluate(int upTo)
        {
            for (; next < upTo; next++)
            {
                trace.Add("operand" + next);
                if (states[next] == "throws") throw new InvalidCastException();
                var index = terminal == "ElementAt" && next == states.Length - 1;
                arguments[next] = index ? 0 : states[next] == "null" ? null : new[] { next };
            }
        }
        return RulesDifferential.Answer(() =>
        {
            var from = 0;
            foreach (var stage in program.Stages)
            {
                Evaluate(stage.Parameters);
                run.Check(from, stage.Checks);
                from = stage.Checks;
            }
            Evaluate(states.Length);
            return run.Run(from);
        }, trace);
    }
}

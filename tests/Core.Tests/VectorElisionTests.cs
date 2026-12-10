using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Core.Rules;

// The tests of the vector elision (docs/design-stage-composition.md, 3.5, 3.6 and 11.2). The elided program runs in the interpreter with vectors of every width that exists (1 is a machine without hardware vectors) over generated predicate trees and arrays of the
// lengths where the loop changes shape. It must give System.Linq's answer or exception, give the answer of the program the ladders make for the same plan with the predicate called per element (the same plan with the elision off), and load exactly the
// vectors the loop of the terminal loads: the trace of a pure predicate is its answer and the coverage of the elements.
internal static class VectorElisionTests
{
    private static readonly int[] Widths = [1, 2, 4, 8, 16];

    private sealed record Shape(string Name, string Kind, Func<IntPredicate, QueryPlan> Plan, Func<int[], Func<int, bool>, object?> Linq);

    private static PlanBuilder Array() => PlanBuilder.From(new ArraySource(new ElementType("int")));

    private static readonly Shape[] Shapes =
    [
        new("Count(p)", "Count", f => Array().Count(true, f), (a, p) => a.Count(p)),
        new("Any(p)", "Any", f => Array().Any(true, f), (a, p) => a.Any(p)),
        new("All(p)", "All", f => Array().All(f), (a, p) => a.All(p)),
        new("First(p)", "First", f => Array().First(false, true, f), (a, p) => a.First(p)),
        new("FirstOrDefault(p)", "First", f => Array().First(true, true, f), (a, p) => a.FirstOrDefault(p)),
        new("Where(p).Count()", "Count", f => Array().Where(f).Count(), (a, p) => a.Where(p).Count()),
        new("Where(p).Any()", "Any", f => Array().Where(f).Any(), (a, p) => a.Where(p).Any()),
        new("Where(p).First()", "First", f => Array().Where(f).First(), (a, p) => a.Where(p).First()),
        new("Where(p).FirstOrDefault()", "First", f => Array().Where(f).First(true), (a, p) => a.Where(p).FirstOrDefault()),
    ];

    private static string Show(Func<object?> run)
    {
        try { return run() is { } value ? value.ToString()! : "null"; }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or IndexOutOfRangeException) { return (ex switch { InvalidOperationException => "InvalidOperationException", ArgumentException => "ArgumentException", _ => "IndexOutOfRangeException" }) + ": " + ex.Message; }
    }

    private static Interpreter Elided(Program program, int[] data, int[] captures, int width) => new(program, [data, .. captures.Cast<object?>()], (_, _) => throw new InvalidOperationException("an elided program calls no lambda"), width);

    /// <summary>The loads the vector loop of a terminal makes over data: a block at a time while a whole vector remains, and for Any, All and First until the block that decides.</summary>
    private static List<int> ExpectedLoads(string kind, int width, int[] data, Func<int, bool> predicate)
    {
        var loads = new List<int>();
        if (width < 2 || data.Length < width) return loads;
        for (var start = 0; start + width <= data.Length; start += width)
        {
            loads.Add(start);
            var block = data.Skip(start).Take(width).Select(predicate).ToArray();
            if (kind == "Any" && block.Any(m => m) || kind == "First" && block.Any(m => m) || kind == "All" && !block.All(m => m)) break;
        }
        return loads;
    }

    /// <summary>The elided programs against System.Linq, against the programs of the ladders and against the coverage the loop must have; the first few differences, or none.</summary>
    internal static List<string> Problems(Func<Program, Program>? mutate = null, int generated = 80, int limit = 6)
    {
        var found = new List<string>();
        var count = 0;
        void Add(string text)
        {
            count++;
            if (found.Count < limit) found.Add(text);
        }
        var random = new Random(11);
        foreach (var tree in VectorFacts.All(generated))
            foreach (var shape in Shapes)
            {
                var plan = shape.Plan(tree.Fact);
                if (SiteCompiler.Compile(plan) is not Compiled { IsElided: true } outcome) { Add($"{shape.Name} {tree.Fact.Body}: the plan was not elided"); continue; }
                var program = mutate == null ? outcome.Program : mutate(outcome.Program);
                Program ladders;
                VectorPredicateElision.Enabled = false;
                try { ladders = ((Compiled)SiteCompiler.Compile(plan)).Program; }
                finally { VectorPredicateElision.Enabled = true; }
                Func<int, bool> predicate = x => VectorFacts.Eval(tree.Fact.Body, x, tree.Captures);
                foreach (var width in Widths)
                    foreach (var data in VectorFacts.Arrays(width, random))
                    {
                        var expected = Show(() => shape.Linq(data, predicate));
                        var interpreter = Elided(program, data, tree.Captures, width);
                        var actual = Show(() => interpreter.Run());
                        var viaLadders = Show(() => new Interpreter(ladders, [data], (_, values) => predicate((int)values[0]!), width).Run());
                        var context = $"{shape.Name} {Describe(tree)} width {width} over [{string.Join(",", data.Take(20))}]";
                        if (actual != expected) Add($"{context}: linq {expected} / elided {actual}");
                        else if (viaLadders != expected) Add($"{context}: linq {expected} / ladders {viaLadders}");
                        var loads = ExpectedLoads(shape.Kind, width, data, predicate);
                        if (!interpreter.VectorLoads.SequenceEqual(loads)) Add($"{context}: loads [{string.Join(",", interpreter.VectorLoads)}], expected [{string.Join(",", loads)}]");
                    }
            }
        if (count > found.Count) found.Add($"... {count} differences in all");
        return found;
    }

    private static string Describe(VectorFacts.Generated tree) => tree.Fact.Body + (tree.Captures.Length == 0 ? "" : " with " + string.Join(",", tree.Captures));

    internal static void EqualsLinq()
    {
        var found = Problems();
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    // The precondition rows of 3.6: each plan below has predicate facts and compiles, and none of them is elided.
    internal static void Preconditions()
    {
        var fact = VectorFacts.All(0).First().Fact;
        var @int = new ElementType("int");
        var plans = new (string Why, QueryPlan Plan)[]
        {
            ("a long array", PlanBuilder.From(new ArraySource(new ElementType("long"))).Count(true, fact)),
            ("a List", PlanBuilder.From(new ListSource(@int)).Where(fact).Count()),
            ("a sequence", PlanBuilder.From(new OpaqueSource(@int, true, true)).Where(fact).Count()),
            ("checked arithmetic", PlanBuilder.From(new ArraySource(@int), null, true).Count(true, fact)),
            ("two Where", Array().Where(fact).Where(fact).Count()),
            ("a Where and a predicate on the terminal", Array().Where(fact).Count(true, fact)),
            ("a Where then All", Array().Where(fact).All(fact)),
            ("a Select first", Array().Select(@int).Count(true, fact)),
            ("no predicate", Array().Count()),
            ("a terminal that is not one of the five", Array().Last(false, true, fact)),
            ("a Where then Last", Array().Where(fact).Last()),
        };
        foreach (var (why, plan) in plans)
        {
            var outcome = SiteCompiler.Compile(plan);
            if (plan.Source is ListSource or OpaqueSource or ArraySource { Element.Display: "long" } && outcome is not Compiled) continue;
            Harness.Require(outcome is not Compiled { IsElided: true }, why + " was elided");
        }
        var counted = plans.Count(p => SiteCompiler.Compile(p.Plan) is Compiled);
        Harness.Require(counted >= 7, "only " + counted + " of the plans compile, so the rows prove little");
        // The control: the same plans with a plain int array, unchecked, one predicate, are elided.
        foreach (var shape in Shapes) Harness.Require(SiteCompiler.Compile(shape.Plan(fact)) is Compiled { IsElided: true }, shape.Name + " is not elided");
    }

    internal static void Evidence()
    {
        var fact = VectorFacts.All(0).First().Fact;
        var elided = (Compiled)SiteCompiler.Compile(Array().Where(fact).Count());
        Harness.Require(elided.Evidence.Elisions.Length == 1 && elided.Evidence.Elisions[0].StartsWith("vector predicate: ", StringComparison.Ordinal) && elided.Evidence.Elisions[0].Contains("cannot throw", StringComparison.Ordinal), "elisions: " + string.Join("; ", elided.Evidence.Elisions));
        Harness.Require(elided.Evidence.Rungs.Length == 1 && elided.Evidence.ChainText.Contains("ArrayWhereIterator", StringComparison.Ordinal), "the chain and the rung of the BCL stay in the evidence: " + elided.Evidence.ChainText + " / " + string.Join(";", elided.Evidence.Rungs));
        Harness.Require(elided.ElidedCaptures.IsEmpty, "a predicate without captures passes none");
        var captured = (Compiled)SiteCompiler.Compile(Array().Count(true, new IntPredicate(new BoolCompare(CompareOp.Less, new IntElement(), new IntCapture(0)), ["limit"])));
        Harness.Require(captured.ElidedCaptures.SequenceEqual(["limit"]) && captured.Program.Parameters.Length == 2 && captured.Program.Parameters[1].Exact && captured.Program.Slots.Length == 0, "the captured int is a parameter after the source, and no slot is left");
        var plain = (Compiled)SiteCompiler.Compile(Array().Where().Count());
        Harness.Require(!plain.IsElided && plain.Evidence.Elisions.Length == 0, "a predicate with no fact says nothing: " + string.Join("; ", plain.Evidence.Elisions));
        var refused = (Compiled)SiteCompiler.Compile(Array().Where(new NotApplied("a call")).Count());
        Harness.Require(!refused.IsElided && refused.Evidence.Elisions.SequenceEqual(["vector not applied (a call)"]), "the reason a predicate has no fact is the evidence: " + string.Join("; ", refused.Evidence.Elisions));
        Harness.Require(refused.Program.Slots.Length == 1, "the ordinary ladder keeps the lambda");
        VectorPredicateElision.Enabled = false;
        try { Harness.Require(!((Compiled)SiteCompiler.Compile(Array().Where(fact).Count())).IsElided, "the toggle did not turn the elision off"); }
        finally { VectorPredicateElision.Enabled = true; }
    }

    // The planted controls: a defect of the vector code that no answer shows must still be found, by the answers or by the coverage.
    internal static void PlantedMask() => Planted(Mutate(expression => expression is VecBinary { Op: VecBinaryOp.Less } less ? less with { Op = VecBinaryOp.Greater } : expression), "a lane mask that compares the other way");

    internal static void PlantedBound() => Planted(Mutate(expression => expression is Binary { Op: BinaryOp.LessOrEqual, Right: Binary { Op: BinaryOp.Subtract } } bound ? bound with { Op = BinaryOp.Less } : expression), "a vector loop that stops one block short (the scalar loop makes up the answer, the coverage does not)");

    internal static void PlantedCount() => Planted(Mutate(expression => expression is VecBinary { Op: VecBinaryOp.Subtract } subtract ? subtract with { Op = VecBinaryOp.Add } : expression), "an accumulator that adds the mask instead of taking it off");

    internal static void PlantedStride() => Planted(program => program with { Body = [.. program.Body.Select(Stride)] }, "a vector loop that advances by one lane");

    internal static void PlantedTail() => Planted(Mutate(expression => expression is Binary { Op: BinaryOp.Less, Left: LocalRef } tail ? tail with { Op = BinaryOp.LessOrEqual } : expression), "a scalar loop that reads one past the end");

    private static void Planted(Func<Program, Program> mutate, string defect)
    {
        var found = Problems(mutate, generated: 30, limit: 1);
        Harness.Require(found.Count > 0, "the tests did not notice " + defect);
    }

    private static Func<Program, Program> Mutate(Func<Expr, Expr> change) => program => program with { Body = [.. program.Body.Select(s => Rewrite(s, change))] };

    private static Stmt Stride(Stmt statement) => statement switch
    {
        If branch => branch with { Then = [.. branch.Then.Select(Stride)], Else = [.. branch.Else.Select(Stride)] },
        WhileLoop loop => loop with { Body = [.. loop.Body.Select(Stride)] },
        Assign { Value: Binary { Op: BinaryOp.Add, Right: LocalRef } add } assign => assign with { Value = add with { Right = new IntConst(1) } },
        _ => statement,
    };

    internal static Stmt RewriteStatement(Stmt statement, Func<Expr, Expr> change) => Rewrite(statement, change);

    private static Stmt Rewrite(Stmt statement, Func<Expr, Expr> change) => statement switch
    {
        Declare declare => declare with { Initializer = declare.Initializer == null ? null : Deep(declare.Initializer, change) },
        Assign assign => assign with { Value = Deep(assign.Value, change) },
        If branch => branch with { Condition = Deep(branch.Condition, change), Then = [.. branch.Then.Select(s => Rewrite(s, change))], Else = [.. branch.Else.Select(s => Rewrite(s, change))] },
        WhileLoop loop => loop with { Condition = Deep(loop.Condition, change), Body = [.. loop.Body.Select(s => Rewrite(s, change))] },
        EnumerateLoop loop => loop with { Body = [.. loop.Body.Select(s => Rewrite(s, change))] },
        TryFinally guarded => guarded with { Body = [.. guarded.Body.Select(s => Rewrite(s, change))] },
        Return { Value: { } value } => new Return(Deep(value, change)),
        DictionaryAdd add => add with { Key = Deep(add.Key, change), Value = Deep(add.Value, change) },
        SetAdd add => add with { Value = Deep(add.Value, change) },
        _ => statement,
    };

    private static Expr Deep(Expr expression, Func<Expr, Expr> change) => change(expression switch
    {
        Binary binary => binary with { Left = Deep(binary.Left, change), Right = Deep(binary.Right, change) },
        Unary unary => unary with { Operand = Deep(unary.Operand, change) },
        VecBinary binary => binary with { Left = Deep(binary.Left, change), Right = Deep(binary.Right, change) },
        VecUnary unary => unary with { Operand = Deep(unary.Operand, change) },
        VecSelect select => select with { Mask = Deep(select.Mask, change), WhenTrue = Deep(select.WhenTrue, change), WhenFalse = Deep(select.WhenFalse, change) },
        VecShift shift => shift with { Operand = Deep(shift.Operand, change) },
        VecEqualsAll equal => equal with { Left = Deep(equal.Left, change), Right = Deep(equal.Right, change) },
        VecSum sum => sum with { Vector = Deep(sum.Vector, change) },
        VecLoad load => load with { Array = Deep(load.Array, change), Index = Deep(load.Index, change) },
        VecBroadcast broadcast => broadcast with { Value = Deep(broadcast.Value, change) },
        Conditional choice => choice with { Condition = Deep(choice.Condition, change), WhenTrue = Deep(choice.WhenTrue, change), WhenFalse = Deep(choice.WhenFalse, change) },
        ReadAt read => read with { Source = Deep(read.Source, change), Index = Deep(read.Index, change) },
        CompareBy compare => compare with { Comparer = Deep(compare.Comparer, change), Left = Deep(compare.Left, change), Right = Deep(compare.Right, change) },
        IsNull isNull => isNull with { Value = Deep(isNull.Value, change) },
        CallSlot call => call with { Arguments = [.. call.Arguments.Select(a => Deep(a, change))] },
        _ => expression,
    });
}

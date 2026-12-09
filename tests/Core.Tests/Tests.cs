using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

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
        ("the rules' programs equal System.Linq in answer and trace for an array and a list source (every chain up to three steps, every terminal)", () => RuleEqual(StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList)),
        ("the rules' programs equal System.Linq in answer and trace for an opaque source over every run-time class, for the combinations the registry holds", () => RuleEqual(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList)),
        ("the numeric rules' programs (Sum, Average, Min, Max over int, long, float, double and decimal, plain and with a selector) equal System.Linq in answer and trace for an array and a list source", () => NumericEqual(StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList)),
        ("the numeric rules' programs equal System.Linq for an opaque source over every run-time class, for the combinations the registry holds", () => NumericEqual(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList)),
        ("the generic Min and Max, MinBy, MaxBy and Aggregate programs equal System.Linq in answer and trace for an array and a list source", () => GenericEqual(StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList)),
        ("the generic Min and Max, MinBy, MaxBy and Aggregate programs equal System.Linq for an opaque source over every run-time class, for the combinations the registry holds", () => GenericEqual(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList)),
        ("the ToHashSet and ToDictionary programs equal System.Linq in answer and trace (every chain up to three steps, with and without a comparer) for an array and a list source", () => CollectionEqual(StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList)),
        ("the ToHashSet and ToDictionary programs equal System.Linq for an opaque source over every run-time class, for the combinations the registry holds", () => CollectionEqual(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList)),
        ("the SequenceEqual program equals System.Linq in answer and trace for a first sequence of every run-time class and a second of every kind (array, List, read-only list, traced sequence, null), with and without a comparer", SequenceEqualAll),
        ("planted control: a SequenceEqual that takes the enumerators in the other order, or a ToDictionary that adds the element first, differs from System.Linq", CollectionPlanted),
        ("the Append and Prepend programs equal System.Linq in answer and trace (every chain of Where, Select, Append and Prepend up to three steps, the terminals that read the iterator's enumerator) for an array, a list and a sealed list source", () => AppendEqual(StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList)),
        ("the Append and Prepend programs equal System.Linq for an opaque source over every run-time class, for the combinations the registry holds", () => AppendEqual(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList)),
        ("LongCount over an Append of a sequence whose disposal throws disposes it twice and surfaces the second "
            + "exception", DisposeDifferential.LongCountDisposesAgain),
        ("the programs of an Append or a Prepend over a sequence, with the Where and Select over it, dispose a source "
            + "whose disposal throws as often as System.Linq does (every terminal)", DisposeDifferential.EqualsLinq),
        ("the answers of the AppendPrepend iterator are written for every source whose class the static type tells, and declined with the BCL file for the ones that depend on the class of a source that it does not", AppendDeclined),
        ("the Concat programs equal System.Linq in answer and trace for one operand over every class of operand and "
            + "every content, empty arrays and lists included", () => ConcatEqual(1, true)),
        ("the Concat programs equal System.Linq in answer and trace for two operands (nothing but arrays, lists "
            + "and sealed lists, empty ones included)", () => ConcatEqual(2, true)),
        ("the Concat programs equal System.Linq in answer and trace for three operands", () => ConcatEqual(3, false)),
        ("the Concat programs read a List subclass that re-implements the interface Count through the interface, as "
            + "System.Linq does", () => ConcatEqual(2, false, true)),
        ("LongCount over a Concat disposes as ConcatIterator does when a part's disposal, MoveNext or GetEnumerator "
            + "throws", ConcatFailureDifferential.Disposal),
        ("a Concat of counts that overflow throws as System.Linq does, in Count, Any, ToArray and ToList",
            ConcatFailureDifferential.Overflow),
        ("a null first or second operand names the same parameter as System.Linq, in call order",
            ConcatFailureDifferential.Nulls),
        ("planted control: a generic Min that takes the other comparison, an Aggregate that folds in the other order, differ from System.Linq", GenericPlanted),
        ("planted control: a numeric program that sums without the first item's special case, or compares the other way, differs from System.Linq", NumericPlanted),
        ("a combination the BCL does not treat alike for every class of an opaque source is declined with the BCL file, and a chain with nothing to fuse is out of scope", Declines),
        ("the checks of a site are the null checks of the BCL in call order, and the evidence names the BCL classes of the chain, deterministically", ChecksAndEvidence),
        ("planted control: a rule's program with a lambda called twice differs from System.Linq", () => RulePlanted(Twice)),
        ("planted control: a rule's program with a changed loop bound differs from System.Linq", () => RulePlanted(Bound)),
        ("the registry of opaque combinations is exactly the set the BCL gives one behaviour for, over every run-time class of the source", OpaqueTable),
        ("the vector elision: generated predicate trees equal System.Linq and the ladders' program in answer and in the vectors loaded, for every width, terminal and length", VectorElisionTests.EqualsLinq),
        ("the vector elision applies to the plan of 3.6 and to no other", VectorElisionTests.Preconditions),
        ("the vector elision is in the evidence with its justification, and a predicate with no fact says why", VectorElisionTests.Evidence),
        ("planted control: a lane mask that compares the other way differs from System.Linq", VectorElisionTests.PlantedMask),
        ("planted control: a vector loop that stops one block short differs in the vectors loaded", VectorElisionTests.PlantedBound),
        ("planted control: a count that adds the mask differs from System.Linq", VectorElisionTests.PlantedCount),
        ("planted control: a vector loop that advances by one lane differs from System.Linq", VectorElisionTests.PlantedStride),
        ("planted control: a scalar loop that reads one past the end differs from System.Linq", VectorElisionTests.PlantedTail),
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

    private static void RuleEqual(params StaticSource[] sources)
    {
        var found = RulesDifferential.Mismatches(RulesDifferential.All(sources), out var compiled, out var declined);
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    private static void NumericEqual(params StaticSource[] sources)
    {
        var found = NumericDifferential.Mismatches(NumericDifferential.All(sources), out var compiled, out _);
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
        Harness.Require(compiled > 40, "only " + compiled + " numeric plans compiled");
    }

    private static void CollectionEqual(params StaticSource[] sources)
    {
        var found = CollectionDifferential.Mismatches(CollectionDifferential.All(sources), out var compiled, out _);
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
        Harness.Require(compiled > 40, "only " + compiled + " collection plans compiled");
    }

    private static void SequenceEqualAll()
    {
        var found = SequenceDifferential.Mismatches(SequenceDifferential.All(StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList, StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList), out var compiled);
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
        Harness.Require(compiled > 40, "only " + compiled + " SequenceEqual plans compiled");
    }

    private static void CollectionPlanted()
    {
        // The key and the element selected in the other order are found by the trace of a ToDictionary; the counts compared the other way by the answer.
        var found = 0;
        foreach (var spec in CollectionDifferential.All(StaticSource.Array).Where(s => s.Case == "Dict-ke" && s.Shape.Length < 2))
        {
            var program = CollectionDifferential.Compile(spec)!;
            program = program with { Body = [.. program.Body.Select(st => VectorElisionTests.RewriteStatement(st, e => e is CallSlot { Arguments.Length: 1 } call && call.Slot.Value % 2 == 1 ? call with { Slot = new SlotId(call.Slot.Value - 1) } : e))] };
            foreach (var data in CollectionDifferential.Data)
                if (CollectionDifferential.Linq(spec, Runtime.Array, data) != CollectionDifferential.Interpreted(program, spec, Runtime.Array, data)) found++;
        }
        Harness.Require(found > 0, "the differential did not notice an element selector replaced by the key selector");
        var other = 0;
        foreach (var spec in SequenceDifferential.All(StaticSource.OpaqueEnumerable).Where(s => s.Second == "list" && !s.Comparer))
        {
            var outcome = (Neemle.LinqLite.Core.Application.Compiled)Neemle.LinqLite.Core.Application.SiteCompiler.Compile(spec.Plan());
            var program = outcome.Program with { Body = [.. outcome.Program.Body.Select(st => VectorElisionTests.RewriteStatement(st, e => e is Binary { Op: BinaryOp.NotEqual } ne ? ne with { Op = BinaryOp.Equal } : e))] };
            foreach (var data in CollectionDifferential.Data)
                if (SequenceDifferential.Linq(spec, Runtime.Array, data) != SequenceDifferential.Interpreted(program, spec, Runtime.Array, data)) other++;
        }
        Harness.Require(other > 0, "the differential did not notice the counts compared the other way");
    }

    private static void AppendEqual(params StaticSource[] sources)
    {
        var found = AppendDifferential.Mismatches(AppendDifferential.All(sources), out var compiled, out _);
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
        Harness.Require(compiled > 40, "only " + compiled + " Append and Prepend plans compiled");
    }

    private static void AppendDeclined()
    {
        // Every plan over a source whose class the static type tells is compiled: the answers of the iterator are written for the sources that the static type fixes (an array, a List, a sealed list), a select over it included.
        foreach (var spec in AppendDifferential.All(StaticSource.Array, StaticSource.List, StaticSource.UserSealedIList))
        {
            var outcome = Neemle.LinqLite.Core.Application.SiteCompiler.Compile(spec.Plan());
            Harness.Require(outcome is Neemle.LinqLite.Core.Application.Compiled, spec + " was not compiled: " + outcome.GetType().Name);
        }
        // Over a source whose class it does not tell, what the iterator answers by asking the sequence for its first item, its last item or an element, or for its count (as the capacity of a dictionary), is declined with the BCL file: it depends on
        // whether the object is a private iterator of System.Linq, which generated code cannot ask. The registry is bypassed to reach the rules.
        Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = true;
        try
        {
            foreach (var spec in AppendDifferential.All(StaticSource.OpaqueEnumerable).Where(s => s.Shape is "A" or "P" or "AA" && s.Case is "First" or "Last" or "ElementAt" or "Dict-kn" or "FirstOrDefault"))
            {
                var outcome = Neemle.LinqLite.Core.Application.SiteCompiler.Compile(spec.Plan());
                Harness.Require(outcome is Neemle.LinqLite.Core.Application.Declined { Reason.Source.File: "AppendPrepend.SpeedOpt.cs" or "ToCollection.cs" }, spec + " was not declined for the BCL file: " + outcome.GetType().Name);
            }
        }
        finally { Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = false; }
    }

    private static void ConcatEqual(int operands, bool wide, bool derived = false)
    {
        var found = ConcatDifferential.Mismatches(operands, wide, out var compiled, derived);
        var text = string.Join(Environment.NewLine, found);
        Harness.Require(found.Count == 0, found.Count + " differences: " + Environment.NewLine + text);
        Harness.Require(compiled > 0, "no Concat plan was compiled");
    }

    private static void GenericEqual(params StaticSource[] sources)
    {
        var found = GenericDifferential.Mismatches(GenericDifferential.All(sources), out var compiled, out _);
        Harness.Require(found.Count == 0, string.Join(Environment.NewLine, found));
        Harness.Require(compiled > 40, "only " + compiled + " generic plans compiled");
    }

    private static void GenericPlanted()
    {
        // A comparison turned around is found by the answer of a Min and a MinBy; the operands of the comparer swapped are found by the trace of the comparisons; the fold with its arguments swapped is found by an Aggregate; a null test turned around by a MinBy over nullable keys.
        var mutations = new (string Case, Func<Expr, Expr> Mutation)[]
        {
            ("Min-string", e => e is Binary { Op: BinaryOp.Less } less ? less with { Op = BinaryOp.Greater } : e),
            ("MinBy-int-int", e => e is Binary { Op: BinaryOp.Less } less ? less with { Op = BinaryOp.Greater } : e),
            ("MaxC-string", e => e is CompareBy compare ? compare with { Left = compare.Right, Right = compare.Left } : e),
            ("Aggregate-sf", e => e is CallSlot { Arguments.Length: 2 } call ? call with { Arguments = [call.Arguments[1], call.Arguments[0]] } : e),
            ("MinBy-int-nint", e => e is IsNull isNull ? isNull with { Negated = !isNull.Negated } : e),
        };
        foreach (var (name, mutation) in mutations)
        {
            var found = 0;
            foreach (var spec in GenericDifferential.All(StaticSource.Array).Where(s => s.Case == name && s.Shape.Length < 2))
            {
                var program = GenericDifferential.Compile(spec)!;
                program = program with { Body = [.. program.Body.Select(s => VectorElisionTests.RewriteStatement(s, mutation))] };
                foreach (var data in GenericDifferential.Data)
                    if (GenericDifferential.Linq(spec, Runtime.Array, data) != GenericDifferential.Interpreted(program, spec, Runtime.Array, data)) found++;
            }
            Harness.Require(found > 0, "the differential did not notice the planted change in " + name);
        }
    }

    private static void NumericPlanted()
    {
        // A Min that takes the other comparison, and a count of the average that starts one too high, are found by the answers.
        foreach (var mutation in new Func<Expr, Expr>[]
        {
            e => e is Binary { Op: BinaryOp.Less } less ? less with { Op = BinaryOp.Greater } : e,
            e => e is Binary { Op: BinaryOp.Add, Right: IntConst { Value: 1 } } add ? add with { Right = new IntConst(2) } : e,
        })
        {
            var found = 0;
            foreach (var spec in NumericDifferential.All(StaticSource.Array).Where(s => s.Op is "Min" or "Average" && s.Kind is "int" or "double" && s.Selector))
            {
                var program = NumericDifferential.Compile(spec)!;
                program = program with { Body = [.. program.Body.Select(s => VectorElisionTests.RewriteStatement(s, mutation))] };
                foreach (var data in NumericDifferential.Data.Take(4))
                    if (NumericDifferential.Linq(spec, Runtime.Array, data) != NumericDifferential.Interpreted(program, spec, Runtime.Array, data)) found++;
            }
            Harness.Require(found > 0, "the differential did not notice the planted change");
        }
    }

    private static void RulePlanted(Func<Stmt, Stmt> mutation)
    {
        var found = RulesDifferential.Mismatches(RulesDifferential.All(StaticSource.Array, StaticSource.List), out _, out _, program => program with { Body = [.. program.Body.Select(s => Rewrite(s, mutation))] }, limit: 1);
        Harness.Require(found.Count > 0, "the differential did not notice the planted change");
    }

    private static Stmt Rewrite(Stmt statement, Func<Stmt, Stmt> mutation) => mutation(statement switch
    {
        EnumerateLoop loop => loop with { Body = [.. loop.Body.Select(s => Rewrite(s, mutation))] },
        WhileLoop loop => loop with { Body = [.. loop.Body.Select(s => Rewrite(s, mutation))] },
        TryFinally guarded => guarded with { Body = [.. guarded.Body.Select(s => Rewrite(s, mutation))] },
        _ => statement,
    });

    private static Stmt Twice(Stmt statement) => statement switch
    {
        EnumerateLoop loop => loop with { Body = [.. loop.Body.SelectMany(s => s is If ? new[] { s, s } : [s])] },
        WhileLoop loop => loop with { Body = [.. loop.Body.SelectMany(s => s is If ? new[] { s, s } : [s])] },
        _ => statement,
    };

    private static Stmt Bound(Stmt statement) => statement switch
    {
        WhileLoop { Condition: Binary { Op: BinaryOp.GreaterOrEqual } condition } loop => loop with { Condition = condition with { Op = BinaryOp.Greater } },
        WhileLoop { Condition: Binary { Op: BinaryOp.Less } condition } loop => loop with { Condition = condition with { Op = BinaryOp.LessOrEqual } },
        _ => statement,
    };

    private static void Declines()
    {
        var bare = Neemle.LinqLite.Core.Application.SiteCompiler.Compile(Plan(StaticSource.List, "", "Count(p)"));
        Harness.Require(bare is Neemle.LinqLite.Core.Application.Declined { Reason.Source.File: "Enumerable.cs", Reason.Source.Member: "TryGetSpan" }, "a bare predicate terminal over a List: " + bare);
        var opaque = Neemle.LinqLite.Core.Application.SiteCompiler.Compile(Plan(StaticSource.OpaqueEnumerable, "S", "Any"));
        Harness.Require(opaque is Neemle.LinqLite.Core.Application.Declined { Reason.Source.File: "Select.SpeedOpt.cs" }, "Any over a Select of an opaque source: " + opaque);
        var nothing = Neemle.LinqLite.Core.Application.SiteCompiler.Compile(Plan(StaticSource.Array, "", "ToArray"));
        Harness.Require(nothing is Neemle.LinqLite.Core.Application.OutOfScope, "a chain with nothing to fuse: " + nothing);
        var collection = PlanBuilder.From(new OpaqueSource(new ElementType("int"), true)).Where().Count();
        Harness.Require(Neemle.LinqLite.Core.Application.SiteCompiler.Compile(collection) is Neemle.LinqLite.Core.Application.Declined, "an ICollection source that is no IList was not declined");
    }

    private static QueryPlan Plan(StaticSource source, string shape, string terminal) => new PlanSpec(source, shape, 0, terminal, 0).Plan();

    private static void ChecksAndEvidence()
    {
        var sink = new List<Neemle.LinqLite.Core.Ports.SiteEvidence>();
        var plan = PlanBuilder.From(new ArraySource(new ElementType("int"))).Where().Select(new ElementType("int")).Count(withPredicate: true);
        var outcome = Neemle.LinqLite.Core.Application.SiteCompiler.Compile(plan, new ListSink(sink)) as Neemle.LinqLite.Core.Application.Compiled;
        Harness.Require(outcome != null, "the site was not compiled");
        var checks = outcome!.Program.Checks.OfType<NullCheck>().Select(c => c.ParameterName).ToArray();
        Harness.Require(checks.SequenceEqual(["source", "predicate", "selector", "predicate"]), "checks: " + string.Join(",", checks));
        Harness.Require(sink.Count == 1 && sink[0].ChainText == "int [] > ArrayWhereIterator > ArrayWhereSelectIterator", "chain: " + sink[0].ChainText);
        var again = Neemle.LinqLite.Core.Application.SiteCompiler.Compile(plan);
        Harness.Require(again.Evidence.ChainText == sink[0].ChainText && again.Evidence.Rungs.SequenceEqual(sink[0].Rungs) && again.Evidence.Status == sink[0].Status, "the evidence of the same plan is not the same");
        var refused = false;
        try { new Interpreter(outcome.Program, [null, 1], (_, _) => true).Run(); }
        catch (ArgumentNullException) { refused = true; }
        Harness.Require(refused, "a null source was not refused");
        Harness.Require(sink[0].Rungs.Length == 1 && sink[0].Status == Neemle.LinqLite.Core.Ports.SiteEvidence.CompiledStatus, "rungs: " + string.Join(";", sink[0].Rungs));
    }

    private sealed class ListSink(List<Neemle.LinqLite.Core.Ports.SiteEvidence> items) : Neemle.LinqLite.Core.Ports.IEvidenceSink
    {
        public void Record(Neemle.LinqLite.Core.Ports.SiteEvidence evidence) => items.Add(evidence);
    }

    private static void OpaqueTable()
    {
        var agree = new SortedSet<string>();
        var disagree = new SortedDictionary<string, string>();
        Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = true;
        try
        {
            foreach (var group in RulesDifferential.All(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList).Where(s => s.Shape != "").GroupBy(Key))
            {
                var found = RulesDifferential.Mismatches(group, out _, out _, limit: 1);
                if (found.Count == 0) agree.Add(group.Key); else disagree[group.Key] = found[0];
            }
        }
        finally { Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = false; }
        Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = true;
        try
        {
            foreach (var group in NumericDifferential.All(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList).Where(s => s.Operators != "").GroupBy(s => Neemle.LinqLite.Core.Rules.Registry.Key(s.Source == StaticSource.OpaqueIList, s.Operators, s.TerminalName)))
            {
                var found = NumericDifferential.Mismatches(group, out _, out _, limit: 1);
                if (found.Count == 0) agree.Add(group.Key); else disagree[group.Key] = found[0];
            }
        }
        finally { Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = false; }
        Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = true;
        try
        {
            foreach (var group in GenericDifferential.All(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList).Where(s => s.Letters != "").GroupBy(s => Neemle.LinqLite.Core.Rules.Registry.Key(s.Source == StaticSource.OpaqueIList, s.Letters, s.TerminalName)))
            {
                var found = GenericDifferential.Mismatches(group, out _, out _, limit: 1);
                if (found.Count == 0) agree.Add(group.Key); else disagree[group.Key] = found[0];
            }
        }
        finally { Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = false; }
        Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = true;
        try
        {
            foreach (var group in AppendDifferential.All(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList).GroupBy(s => Neemle.LinqLite.Core.Rules.Registry.Key(s.Source == StaticSource.OpaqueIList, s.Shape, s.TerminalName)))
            {
                var found = AppendDifferential.Mismatches(group, out var compiledHere, out _, limit: 1);
                if (compiledHere == 0) continue;
                if (found.Count == 0) agree.Add(group.Key); else disagree[group.Key] = found[0];
            }
        }
        finally { Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = false; }
        Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = true;
        try
        {
            foreach (var group in CollectionDifferential.All(StaticSource.OpaqueEnumerable, StaticSource.OpaqueIList).Where(s => s.Letters != "").GroupBy(s => Neemle.LinqLite.Core.Rules.Registry.Key(s.Source == StaticSource.OpaqueIList, s.Letters, s.TerminalName)))
            {
                var found = CollectionDifferential.Mismatches(group, out _, out _, limit: 1);
                if (found.Count == 0) agree.Add(group.Key); else disagree[group.Key] = found[0];
            }
        }
        finally { Neemle.LinqLite.Core.Rules.Registry.TrustOpaque = false; }
        Harness.Require(disagree.Count > 0, "no combination disagrees, the derivation proves nothing");
        var table = Neemle.LinqLite.Core.Rules.Registry.OpaqueTable;
        var missing = agree.Except(table).ToArray();
        var extra = table.Except(agree).ToArray();
        Harness.Require(missing.Length == 0 && extra.Length == 0, "the registry differs from the derived set; derived but not registered: " + string.Join(", ", missing) + "; registered but not derived: " + string.Join(", ", extra));
    }

    private static string Key(PlanSpec spec) => Neemle.LinqLite.Core.Rules.Registry.Key(spec.Source == StaticSource.OpaqueIList, spec.Shape, spec.Terminal);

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

using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Application;
using Neemle.LinqLite.Core.Plan;
using Neemle.LinqLite.Roslyn;

// The plan reader (docs/design-stage-composition.md, 2.3, 2.6, 8.1 and 3.1) on small compilations: the plan of each chain shape, the source classes, what is out of scope and why, the lambda slots with their captures and delegates, nested sites, type parameters, and the dry
// run's class chain. The negative controls are the sites the front must not model.
internal static class PlanTests
{
    private const string Types = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public sealed class Sealed : IList<int>
        {
            private readonly List<int> items = new();
            public int this[int index] { get => items[index]; set => items[index] = value; }
            public int Count => items.Count;
            public bool IsReadOnly => false;
            public void Add(int item) => items.Add(item);
            public void Clear() => items.Clear();
            public bool Contains(int item) => items.Contains(item);
            public void CopyTo(int[] array, int arrayIndex) => items.CopyTo(array, arrayIndex);
            public IEnumerator<int> GetEnumerator() => items.GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
            public int IndexOf(int item) => items.IndexOf(item);
            public void Insert(int index, int item) => items.Insert(index, item);
            public bool Remove(int item) => items.Remove(item);
            public void RemoveAt(int index) => items.RemoveAt(index);
        }
        public sealed class SealedBag : ICollection<int>
        {
            private readonly List<int> items = new();
            public int Count => items.Count;
            public bool IsReadOnly => false;
            public void Add(int item) => items.Add(item);
            public void Clear() => items.Clear();
            public bool Contains(int item) => items.Contains(item);
            public void CopyTo(int[] array, int arrayIndex) => items.CopyTo(array, arrayIndex);
            public IEnumerator<int> GetEnumerator() => items.GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
            public bool Remove(int item) => items.Remove(item);
        }
        public class Derived : List<int> { }
        public class Open : IList<int> { public int this[int i] { get => 0; set { } } public int Count => 0; public bool IsReadOnly => true; public void Add(int x) { } public void Clear() { } public bool Contains(int x) => false; public void CopyTo(int[] a, int i) { } public IEnumerator<int> GetEnumerator() => null!; IEnumerator IEnumerable.GetEnumerator() => null!; public int IndexOf(int x) => 0; public void Insert(int i, int x) { } public bool Remove(int x) => false; public void RemoveAt(int i) { } }
        """;

    /// <summary>A method `M` with the given parameters (and type parameters, `("<T>", "where T : class")`) whose one statement is the expression; the root is that call.</summary>
    private static (InvocationExpressionSyntax Root, Compilations.Result Compilation) Compile(string expression, string parameters, string members = "", bool checkedArithmetic = false, (string Parameters, string Constraints)? generic = null, string around = "$")
    {
        var compilation = Compilations.Of($$"""
            {{Types}}
            public static class C
            {
                private sealed class Hidden { }
                {{members}}
                public static object M{{generic?.Parameters}}({{parameters}}) {{generic?.Constraints}}
                {
                    var r = {{around.Replace("$", expression)}};
                    return r;
                }
            }
            """, checkedArithmetic);
        return (compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().First(i => i.ToString() == expression), compilation);
    }

    private static PlanOutcome Read(string expression, string parameters = "int[] a, int limit", string members = "", ReadOptions? options = null, (string, string)? generic = null, bool checkedArithmetic = false)
    {
        var (root, compilation) = Compile(expression, parameters, members, checkedArithmetic, generic);
        return PlanReader.Read(root, compilation.Model, new SiteId(7), options);
    }

    private static PlanSet Set(string expression, string parameters = "int[] a, int limit", string members = "", ReadOptions? options = null, (string, string)? generic = null, bool checkedArithmetic = false)
    {
        var outcome = Read(expression, parameters, members, options, generic, checkedArithmetic);
        Harness.Require(outcome is PlanRead, $"{expression}: {(outcome as PlanOutOfScope)?.Why}");
        return ((PlanRead)outcome).Set;
    }

    private static string Why(string expression, string parameters = "int[] a, int limit", string members = "")
    {
        var outcome = Read(expression, parameters, members);
        Harness.Require(outcome is PlanOutOfScope, $"{expression} was read as a plan");
        return ((PlanOutOfScope)outcome).Why;
    }

    internal static void ReadsNeedNoStage()
    {
        var plan = Set("a.Concat(b).Concat(l).Append(-1).Count()", "int[] a, int[] b, List<int> l").Outer.Plan;
        Harness.Require(!plan.Staged, "reads of locals and constants were staged");
        var slots = plan.Operators.Select(o => o switch { ConcatOp c => c.Second, AppendOp p => p.Element, _ => null });
        Harness.Require(slots.OfType<ValueSlot>().All(s => s.Plain), "an operand that cannot run code is not plain");
        var user = Set("a.Concat(b).Concat(Make()).Count()", "int[] a, int[] b", "static int[] Make() => new int[1];");
        Harness.Require(user.Outer.Plan.Staged, "a call as an operand was not staged");
        const string members = "class Probe { public static implicit operator int(Probe p) => 0; }";
        var converted = Set("a.Concat(a).Append(probe).Count()", "int[] a, Probe probe", members).Outer.Plan;
        Harness.Require(converted.Staged, "a local read through a user-defined conversion was not staged");
        const string money = "public struct Money { public static implicit operator Money(int value) => default; }";
        var literal = Set("m.Concat(m).Append(5).Count()", "Money[] m", money).Outer.Plan;
        Harness.Require(literal.Staged, "a constant converted by a user-defined conversion was not staged");
    }

    internal static void CallOperandsAreNotPlain()
    {
        const string members = "static int[] Make() => new int[1];";
        string[] calls =
        [
            "a.Concat(b).Concat(Make()).Count()", "a.Concat(b).Append(Make().Length).Count()",
            "a.Concat(b).Prepend(Make().Length).Count()", "a.Concat(b).DefaultIfEmpty(Make().Length).Count()",
        ];
        foreach (var call in calls)
        {
            var slots = Set(call, "int[] a, int[] b", members).Outer.Plan.Operators.Select(o => o switch
            {
                ConcatOp c => c.Second,
                AppendOp p => p.Element,
                PrependOp p => p.Element,
                DefaultIfEmptyOp { Default: { } d } => d,
                _ => null,
            }).OfType<ValueSlot>();
            Harness.Require(slots.Any(s => !s.Plain), call + ": the operand that runs code was plain");
        }
    }

    internal static void StagedRunLimit()
    {
        string Run(int operands) =>
            "a.Concat(b)" + string.Concat(Enumerable.Repeat(".Concat(Make())", operands - 1)) + ".Count()";
        const string members = "static int[] Make() => new int[1];";
        var below = Read(Run(ConcatLimit.MostStaged - 1), "int[] a, int[] b", members);
        Harness.Require(below is PlanRead, "a staged run below the limit was not read");
        var at = Read(Run(ConcatLimit.MostStaged), "int[] a, int[] b", members);
        Harness.Require(at is PlanOutOfScope { Why: ConcatLimit.StagedReason }, "a staged run at the limit was read");
    }

    internal static void PlainOperandsJoinTheStage()
    {
        var run = string.Concat(Enumerable.Repeat(".Concat(b)", ConcatLimit.MostStaged - 4));
        var plan = Set("a.Concat(b).Concat(Make())" + run + ".ElementAt(limit)", "int[] a, int[] b, int limit",
            "static int[] Make() => new int[1];").Outer.Plan;
        Harness.Require(plan.Staged, "the call among the operands was not staged");
        var outcome = SiteCompiler.Compile(plan);
        Harness.Require(outcome is Compiled, "the site was not compiled: " + (outcome as OutOfScope)?.Why);
        var program = ((Compiled)outcome).Program;
        var sizes = program.Stages.Select(s => s.Parameters)
            .Zip(program.Stages.Skip(1).Select(s => s.Parameters).Append(program.Parameters.Length), (a, b) => b - a);
        Harness.Require(sizes.All(size => size <= 4), "a stage takes more than five parameters, its state included");
        var needed = program.Parameters.Length / 4 + 1;
        Harness.Require(program.Stages.Length <= needed,
            $"{program.Stages.Length} stages for {program.Parameters.Length} operands, {needed} are enough");
    }

    internal static void PlainRunIsOneArgument()
    {
        const string parameters = "int[] a, int[] b, List<int> l, int limit";
        var run = string.Concat(Enumerable.Repeat(".Concat(b)", PackedRun.ParameterLimit));
        var packed = Set("a" + run + ".ElementAt(limit)", parameters).Outer;
        Harness.Require(packed.Arguments.Length == 2, $"{packed.Arguments.Length} arguments for a plain run");
        var parts = packed.Arguments.Select(Text).First();
        Harness.Require(parts == PackedRun.Text("int", ["a", "b", "b", "b", "b", "b"]), parts);
        var short_ = Set("a.Concat(b).Concat(l).ElementAt(limit)", parameters).Outer;
        Harness.Require(short_.Arguments.Length == 4, "a run that fits was packed");
        string Of(int calls, string terminal) =>
            "a" + string.Concat(Enumerable.Repeat(".Concat(b)", calls)) + terminal;
        var edge = PackedRun.ParameterLimit - 1;
        Harness.Require(Set(Of(edge, ".Count()"), parameters).Outer.Arguments.Length == edge + 1,
            "a run of exactly the limit was packed");
        Harness.Require(Set(Of(edge + 1, ".Count()"), parameters).Outer.Arguments.Length == 1,
            "a run over it was not packed");
        Harness.Require(Set(Of(edge - 1, ".ElementAt(limit)"), parameters).Outer.Arguments.Length == edge + 1,
            "a run of exactly the limit with an index was packed");
        Harness.Require(Set(Of(edge, ".ElementAt(limit)"), parameters).Outer.Arguments.Length == 2,
            "the index of ElementAt was not counted: a run over the limit was not packed");
        Harness.Require(Set(Of(edge, ".Contains(limit)"), parameters).Outer.Arguments.Length == 2,
            "the value of Contains was not counted: a run over the limit was not packed");
        var members = "static int[] Make() => new int[1];";
        var staged = Set("a.Concat(b)" + run + ".Concat(Make()).Count()", parameters, members);
        Harness.Require(staged.Outer.Arguments.Length > 7, "a staged run was packed");
    }

    internal static void RunOperandsOfOtherStaticTypesAreNotPacked()
    {
        const string parameters = "object[] o, string[] s, List<object> lo, List<string> ls, Derived d, int[] a";
        string[] covariant = [
            "o.Concat(o).Concat(s).Concat(o).Concat(o).Concat(o).Count()",
            "lo.Concat(lo).Concat(ls).Concat(lo).Concat(lo).Concat(lo).Count()",
        ];
        foreach (var call in covariant)
            Harness.Require(Read(call, parameters) is PlanOutOfScope, call + " was read, an operand has another type");
        var derived = Set("a.Concat(a).Concat(d).Concat(a).Concat(a).Concat(a).Count()", parameters).Outer;
        Harness.Require(SiteCompiler.Compile(derived.Plan) is Compiled, "a List subclass in a run was not composed");
        Harness.Require(Text(derived.Arguments[0]) == PackedRun.Text("int", ["a", "a", "d", "a", "a", "a"]),
            "a List subclass is one operand of the array like any other: " + Text(derived.Arguments[0]));
    }

    internal static void StagedRefusals()
    {
        const string members = "static int[] Make() => new int[1]; static Func<int, bool> Pick() => x => true; "
            + "static int Index() => 0;";
        const string parameters = "int[] a, int[] b, int limit";
        string[] refused =
        [
            "a.Concat(Make()).Where(Pick()).Count()",
            "Enumerable.ElementAt(index: Index(), source: a.Concat(b))",
        ];
        string[] reasons = ["delegate argument", "names its arguments"];
        for (var i = 0; i < refused.Length; i++)
            Harness.Require(Why(refused[i], parameters, members).Contains(reasons[i], StringComparison.Ordinal),
                refused[i] + " was not refused for its reason: " + reasons[i]);
    }

    internal static void Concats()
    {
        var unit = Set("a.Concat(b).Concat(l).Concat(s).Count()", "int[] a, int[] b, List<int> l, Sealed s").Outer;
        Harness.Require(unit.Plan.Operators is [ConcatOp { Class: ArraySource, Second.Name: "operand0" },
            ConcatOp { Class: ListSource }, ConcatOp { Class: UserSealedIListSource }],
            "the operators: " + unit.Plan.Operators);
        var passed = unit.Arguments.Select(Text);
        Harness.Require(passed.SequenceEqual(["a", "b", "l", "s"]), "the operands follow the source");
        var opaque = Set("a.Concat(e).Count()", "int[] a, IEnumerable<int> e").Outer;
        Harness.Require(opaque.Plan.Operators is [ConcatOp { Class: OpaqueSource }], "an interface operand is opaque");
        var outcome = SiteCompiler.Compile(opaque.Plan);
        Harness.Require(outcome is Declined { Reason.Source.File: "Concat.cs" }, "an opaque operand is declined");
        var none = Why("a.Concat(null!).Count()");
        Harness.Require(none.Contains("type of the operand", StringComparison.Ordinal), "a null literal has no class");
    }

    internal static void ConcatMoves()
    {
        const string parameters = "int[] a, int[] b, object o, Probe probe, string[] s, string[] t, int limit";
        const string members = "static int[] Make() => new int[1]; "
            + "class Probe { public static implicit operator int(Probe p) => 0; }";
        string[] admitted =
        [
            "a.Concat(Make()).Count()", "a.Concat((int[])null!).Count()", "a.Concat(Make()).Count(x => x > 1)",
            "a.Concat(b).ElementAt(0)", "a.Concat(b).ElementAt(limit)", "a.Concat(b).Count(x => Make().Length > x)",
            "s.Concat(t).Contains((string)null!)", "a.Concat(b).Contains(limit)",
            "a.Concat(b).Concat((int[])o).Count()",
        ];
        foreach (var call in admitted)
        {
            var operators = Set(call, parameters, members).Outer.Plan.Operators;
            Harness.Require(operators is [ConcatOp { Class: ArraySource }, ..], call + " was refused for its operand");
        }
        DefaultComparers(parameters, members);
    }

    private static void DefaultComparers(string parameters, string members)
    {
        foreach (var (call, expected) in new[]
            {
                ("a.Concat(b).Contains(limit, EqualityComparer<int>.Default)", true),
                ("a.Concat(b).Contains(limit, Probe.Comparer)", false),
            })
        {
            var (root, compilation) = Compile(call, parameters, members + " static class Probe { "
                + "public static IEqualityComparer<int> Comparer => EqualityComparer<int>.Default; }");
            var argument = root.ArgumentList.Arguments[1].Expression;
            Harness.Require(ConcatOperands.Moves(argument, compilation.Model) == expected, call + " was misjudged");
        }
    }

    internal static void ConcatAfterTerminal()
    {
        const string parameters = "int[] a, int[] b, int limit";
        const string members = "static int[] Make() => new int[1];";
        string[] shapes =
        [
            "a.ToArray().Concat(Make()).Count()", "a.ToArray().Concat(Make()).ElementAt(limit)",
            "Enumerable.Concat(a.ToArray(), Make()).Last()", "Enumerable.Concat(a.ToList(), Make()).Last()",
            "a.ToList().Concat(Make()).ToArray()", "a.Concat(b).ToArray().Concat(Make()).Count()",
        ];
        foreach (var call in shapes)
            Harness.Require(Set(call, parameters, members).Outer.Plan.Operators is [ConcatOp, ..],
                call + " has no Concat in its outer unit");
    }

    internal static void ConcatStageMoves()
    {
        const string parameters = "int[] a, int[] b, int limit, object o";
        const string members = "static int[] Make() => new int[1];";
        string[] admitted =
        [
            "a.Where(x => x > 1).Concat(b).Count()", "a.Select(x => x + 1).Concat(new[] { 1 }).Count()",
            "a.Where(x => x > 1).Concat((int[])null!).Count()", "a.Where(x => x > 1).Select(x => x).Concat(b).Last()",
            "a.Where(x => x > 1).Concat((int[])o).Count()",
        ];
        foreach (var call in admitted)
            Harness.Require(Set(call, parameters, members).Outer.Plan.Operators is [.., ConcatOp],
                call + " has no Concat after its stages");
    }

    internal static void ConcatStepsMove()
    {
        const string parameters = "int[] a, int[] b, int limit";
        const string members = "static int[] Make() => new int[1];";
        (string Call, bool Moves)[] rows =
        [
            ("a.Concat(b).Count()", true), ("a.Count()", true), ("a.Concat(Make()).Count()", true),
            ("a.Concat(b).ElementAt(Make().Length)", false), ("a.Concat(b).Concat(Make()).Count()", false),
            ("a.Concat(b).Where(x => x > 1).ElementAt(Make().Length)", false),
            ("a.Concat(b).Where(x => x > 1).Count()", true), ("a.Concat(b).ElementAt(limit)", true),
        ];
        foreach (var (call, moves) in rows)
        {
            var (root, compilation) = Compile(call, parameters, members);
            Harness.Require(ConcatOperands.StepsMove(StepsOf(root), compilation.Model) == moves,
                call + " was misjudged");
        }
    }

    internal static void ConcatStepsMoveBehindCalls()
    {
        const string parameters = "int[] a, int[] b, int limit, object o, Cv cv";
        const string members = """
            static int[] Make() => new int[1];
            public sealed class Cv { public static explicit operator int[](Cv value) => new int[1]; }
            """;
        (string Call, bool Moves)[] rows =
        [
            ("a.Where(x => x > 1).Concat((int[])o).Count()", false),
            ("a.Select(x => x + 1).Concat((int[])o).Last()", false),
            ("a.Where(x => x > 1).Concat(((int[])o).Select(y => y + 1)).ToArray()", false),
            ("a.Where(x => x > 1).Concat((System.Collections.Generic.IEnumerable<int>)o).Count()", false),
            ("a.Select(x => x + 1).Concat((int[])cv).Last()", false),
            ("a.Where(x => x > 1).Concat((int[])null!).Count()", true),
            ("a.Where(x => x > 1).Concat(Make()).Count()", false),
            ("a.Select(x => x + 1).Concat(Make()).Last()", false),
            ("a.Skip(1).Take(2).Concat(Make()).Last()", false), ("a.Where(x => x > 1).Concat(b).Count()", true),
            ("a.Where(x => x > 1).Concat(b.Where(y => y > 1)).ToArray()", true),
            ("a.Select(x => x + 1).Concat((int[])null!).Last()", true),
            ("a.Where(x => x > 1).Concat(b).ElementAt(Make().Length)", false),
        ];
        foreach (var (call, moves) in rows)
        {
            var (root, compilation) = Compile(call, parameters, members);
            Harness.Require(ConcatOperands.StepsMove(StepsOf(root), compilation.Model) == moves,
                call + " was misjudged");
        }
    }

    private static List<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> StepsOf(
        InvocationExpressionSyntax root)
    {
        var steps = new List<(string, IReadOnlyList<ExpressionSyntax>)>();
        ExpressionSyntax? at = root;
        while (at is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } call)
        {
            steps.Insert(0, (member.Name.Identifier.Text, [.. call.ArgumentList.Arguments.Select(x => x.Expression)]));
            at = member.Expression;
        }
        return steps;
    }

    internal static void Shapes()
    {
        var set = Set("a.Where(x => x > 2).Select(x => x * 2).Count(x => x != 4)");
        var plan = set.Outer.Plan;
        Harness.Require(set.Units.Length == 1 && set.Outer.Site == new SiteId(7) && plan.Context == new PlanContext(new SiteId(7), false), "one unit with the site id and an unchecked context");
        Harness.Require(plan.Source is ArraySource { Element.Display: "int" }, "the source is an int array: " + plan.Source);
        Harness.Require(plan.Operators.Length == 2 && plan.Operators[0] is WhereOp { Predicate: { Id.Value: 0, Input.Display: "int", Output.Display: "bool" } } && plan.Operators[1] is SelectOp { Selector: { Id.Value: 1, Output.Display: "int" } }, "the operators are Where then Select with slots 0 and 1");
        Harness.Require(plan.Terminal is CountT { Predicate.Id.Value: 2 }, "the terminal is Count with the predicate in slot 2: " + plan.Terminal);
        Harness.Require(((WhereOp)plan.Operators[0]).Predicate.Fact is IntPredicate && ((SelectOp)plan.Operators[1]).Selector.Fact == null && ((CountT)plan.Terminal).Predicate!.Fact is IntPredicate, "the predicates have a fact and the selector has none");
        Harness.Require(set.Outer.Arguments.Length == 1 && set.Outer.Arguments[0] is TextArgument { Text: "a" }, "the call passes the source, the lambdas are local functions");
        Harness.Require(((WhereOp)plan.Operators[0]).Predicate.Inline is not null, "the lambda is inlined");
        // The same chain written as static calls.
        var statics = Set("Enumerable.Count(Enumerable.Select(Enumerable.Where(a, x => x > 2), x => x * 2), x => x != 4)").Outer.Plan;
        Harness.Require(statics.Operators.Length == 2 && statics.Terminal is CountT { Predicate: not null } && statics.Source is ArraySource, "the static call form reads as the dotted one");
    }

    internal static void Terminals()
    {
        (string Call, Func<Terminal, bool> Is)[] rows =
        [
            ("a.Count()", t => t is CountT { Predicate: null }), ("a.Any(x => x > 1)", t => t is AnyT { Predicate: not null }), ("a.All(x => x > 1)", t => t is AllT { Predicate: not null }), ("a.First()", t => t is FirstT { OrDefault: false, Predicate: null }),
            ("a.FirstOrDefault(x => x > 1)", t => t is FirstT { OrDefault: true, Predicate: not null }), ("a.Last()", t => t is LastT { OrDefault: false }),
            ("a.ElementAt(limit + 1)", t => t is ElementAtT { OrDefault: false, Index.Name: "index" }),
            ("a.ToArray()", t => t is ToArrayT), ("a.ToList()", t => t is ToListT),
            ("a.Sum()", t => t is SumT { Kind: "int", Selector: null, Nullable: false }), ("a.Sum(x => (int?)x)", t => t is SumT { Kind: "int", Nullable: true, Selector: { Output.Display: "int?" } }),
            ("a.Select(x => (double?)x).Average()", t => t is AverageT { Kind: "double", Nullable: true, Selector: null }), ("a.Select(x => (long?)x).Min()", t => t is MinT { Kind: "long", Nullable: true }),
            ("a.Single()", t => t is SingleT { OrDefault: false, Predicate: null, Default: null }), ("a.Single(x => x > 1)", t => t is SingleT { OrDefault: false, Predicate: not null, Default: null }),
            ("a.SingleOrDefault(7)", t => t is SingleT { OrDefault: true, Predicate: null, Default.Name: "defaultValue" }),
            ("a.Select(x => x.ToString()).Min()", t => t is ExtremeT { Max: false, Type.Display: "string", AcceptsNull: true, Selector: null, Comparer: null }),
            ("a.Min(Comparer<int>.Default)", t => t is ExtremeT { Max: false, Type.Display: "int", AcceptsNull: false, Comparer: not null }), ("a.Select(x => (int?)x).Max(Comparer<int?>.Default)", t => t is ExtremeT { Max: true, Type.Display: "int?", AcceptsNull: true, Comparer: not null }),
            ("a.Max(x => x.ToString())", t => t is ExtremeT { Max: true, Type.Display: "string", Selector.Output.Display: "string" }),
            ("a.MinBy(x => x % 3)", t => t is ExtremeByT { Max: false, Key.Display: "int", KeyAcceptsNull: false, ElementAcceptsNull: false, Comparer: null }), ("a.MaxBy(x => x.ToString(), StringComparer.Ordinal)", t => t is ExtremeByT { Max: true, Key.Display: "string", KeyAcceptsNull: true, Comparer.Name: "comparer" }),
            ("a.Select(x => x.ToString()).MinBy(s => s.Length)", t => t is ExtremeByT { ElementAcceptsNull: true, KeyAcceptsNull: false }),
            ("a.Where(x => x > 1).ToHashSet()", t => t is ToHashSetT { Comparer: null }), ("a.Select(x => x.ToString()).ToHashSet(StringComparer.Ordinal)", t => t is ToHashSetT { Comparer.Name: "comparer" }),
            ("a.ToDictionary(x => x % 3)", t => t is ToDictionaryT { Key.Display: "int", Value.Display: "int", ElementSelector: null, Comparer: null }),
            ("a.ToDictionary(x => x, x => x.ToString(), EqualityComparer<int>.Default)", t => t is ToDictionaryT { Value.Display: "string", ElementSelector: not null, Comparer.Name: "comparer" }), ("a.ToDictionary(x => x.ToString(), StringComparer.Ordinal)", t => t is ToDictionaryT { Key.Display: "string", ElementSelector: null, Comparer: not null }),
            ("a.Aggregate((s, x) => s + x)", t => t is AggregateT { Seed: null, ResultSelector: null, Func: { Input.Display: "int", Input2.Display: "int", Output.Display: "int" } }), ("a.Aggregate(limit, (s, x) => s + x)", t => t is AggregateT { Seed.Name: "seed", ResultSelector: null, Func.Input2.Display: "int" }),
            ("a.Aggregate(\"\", (s, x) => s + x, s => s.Length)", t => t is AggregateT { Seed: { Type.Display: "string" }, Func: { Input.Display: "string", Input2.Display: "int", Output.Display: "string" }, ResultSelector: { Input.Display: "string", Output.Display: "int" } }),
        ];
        foreach (var (call, expected) in rows)
        {
            var unit = Set(call).Outer;
            Harness.Require(expected(unit.Plan.Terminal), call + " is " + unit.Plan.Terminal);
        }
        foreach (var (call, expected) in new (string, Func<Terminal, bool>)[] { ("e.SequenceEqual(a)", t => t is SequenceEqualT { Second.Name: "second", Comparer: null }), ("e.SequenceEqual(a, EqualityComparer<int>.Default)", t => t is SequenceEqualT { Comparer.Name: "comparer" }) })
        {
            var unit = Set(call, "IEnumerable<int> e, int[] a").Outer;
            Harness.Require(expected(unit.Plan.Terminal) && unit.Arguments.Select(Text).First() == "e", call + " is " + unit.Plan.Terminal);
        }
        // Append and Prepend are operators with a value of the call each, in call order, then the terminal's own.
        var appended = Set("a.Append(limit).Where(x => x > 1).Prepend(limit + 1).Count(x => x > 2)").Outer;
        Harness.Require(appended.Plan.Operators.Length == 3 && appended.Plan.Operators[0] is AppendOp { Element.Name: "element0" } && appended.Plan.Operators[2] is PrependOp { Element.Name: "element1" }, "the operators: " + string.Join(", ", appended.Plan.Operators));
        Harness.Require(appended.Arguments.Select(Text).SequenceEqual(["a", "limit", "limit + 1"]), "the values of the call come in call order: " + string.Join(" | ", appended.Arguments.Select(Text)));
        // DefaultIfEmpty is an operator with a value of the call when it is given one, and LongCount is the Count terminal that counts in a long.
        var defaults = Set("a.DefaultIfEmpty().Where(x => x > 1).DefaultIfEmpty(limit).LongCount()").Outer;
        Harness.Require(defaults.Plan.Operators is [DefaultIfEmptyOp { Default: null }, WhereOp, DefaultIfEmptyOp { Default.Name: "element0" }] && defaults.Plan.Terminal is CountT { Long: true, Predicate: null } && defaults.Arguments.Select(Text).SequenceEqual(["a", "limit"]), "the plan of DefaultIfEmpty and LongCount: " + string.Join(", ", defaults.Plan.Operators) + " " + defaults.Plan.Terminal);
        var contains = Set("e.Contains(limit)", "IEnumerable<int> e, int limit").Outer;
        Harness.Require(contains.Plan.Terminal is ContainsT { Value: { Name: "value", Type.Display: "int" } } && contains.Arguments.Select(Text).SequenceEqual(["e", "limit"]), "Contains takes its value after the source");
        var element = Set("a.ElementAt(limit + 1)").Outer;
        Harness.Require(element.Arguments.Select(Text).SequenceEqual(["a", "limit + 1"]), "the index is passed after the source: " + string.Join(" | ", element.Arguments.Select(Text)));
    }

    private static string Text(CallArgument argument) => argument is TextArgument text ? text.Text : "unit " + ((UnitResultArgument)argument).Unit;

    internal static void Sources()
    {
        (string Parameters, Func<Source, bool> Is)[] rows =
        [
            ("int[] s", c => c is ArraySource), ("List<int> s", c => c is ListSource), ("Derived s", c => c is ListSource), ("Sealed s", c => c is UserSealedIListSource { TypeName: "global::Sealed" }),
            ("SealedBag s", c => c is UserSealedCollectionSource { IsCollection: true, IsList: false }), ("Open s", c => c is OpaqueSource { IsCollection: true, IsList: true }),
            ("IEnumerable<int> s", c => c is OpaqueSource { IsCollection: false, IsList: false }), ("IList<int> s", c => c is OpaqueSource { IsCollection: true, IsList: true }),
            ("ICollection<int> s", c => c is OpaqueSource { IsCollection: true, IsList: false }), ("HashSet<int> s", c => c is OpaqueSource { IsCollection: true, IsList: false }),
            ("IReadOnlyList<int> s", c => c is OpaqueSource { IsCollection: false }), ("string s", c => c is OpaqueSource { Element.Display: "char" }),
        ];
        foreach (var (parameters, expected) in rows)
        {
            var plan = Set(parameters.Contains("string") ? "s.Where(x => x != 'a').Count()" : "s.Where(x => x != 1).Count()", parameters).Outer.Plan;
            Harness.Require(expected(plan.Source), parameters + " is " + plan.Source);
        }
        var parameter = Set("s.Where(x => x > 1).Count()", "TList s", generic: ("<TList>", "where TList : IList<int>")).Outer.Plan;
        Harness.Require(parameter.Source is OpaqueSource { IsCollection: true, IsList: true } && parameter.TypeParameters.IsEmpty, "a source that is a type parameter is opaque with the traits of its constraint, and the helper takes the interface: " + parameter.Source);
    }

    internal static void NotModelled()
    {
        (string Call, string Fragment)[] rows =
        [
            ("a.Skip(1).Count()", "Skip"), ("a.Where(x => x > 1).Take(2).ToArray()", "Take"), ("a.Aggregate(Add)", "Aggregate"), ("a.ToLookup(x => x)", "Runtime Lookup"), ("a.ToDictionary(Even2)", "ToDictionary"), ("a.Select(x => new KeyValuePair<int, int>(x, x)).ToDictionary()", "pairs"), ("a.Skip(1).ToHashSet()", "Skip"), ("a.Aggregate(0, Add)", "Aggregate"), ("a.MinBy(Even2)", "MinBy"), ("a.Min(Even2)", "Min"), ("a.Single(Even)", "Single"), ("a.LongCount(Even)", "LongCount"),
            ("a.Where((x, i) => x > i).Count()", "Where"), ("a.Select((x, i) => x + i).Count()", "Select"), ("a.Where(Even).Count()", "Where"), ("a.Count(Even)", "Count"), ("a.All(Even)", "All"),
            ("a.FirstOrDefault(5)", "FirstOrDefault"), ("a.ElementAt(^1)", "ElementAt"), ("e.Contains(1, null)", "Contains"), ("a.Where(predicate: x => x > 1).Count()", "Where"),
            ("a.OrderBy(x => x).ToArray()", "OrderBy"), ("a.AsEnumerable().Count()", "AsEnumerable"),
        ];
        foreach (var (call, fragment) in rows)
        {
            string why;
            try { why = Why(call, "int[] a, int limit, IEnumerable<int> e", "private static bool Even(int x) => x % 2 == 0; private static int Add(int s, int x) => s + x; private static int Even2(int x) => x % 2;"); }
            catch (IndexOutOfRangeException) { throw new InvalidOperationException("crash on " + call); }
            Harness.Require(why.Contains(fragment, StringComparison.Ordinal), $"{call}: the reason does not name {fragment}: {why}");
        }
        foreach (var call in new[] { "e.Min()", "e.Max(Comparer<T>.Default)", "e.MinBy(x => 1)", "e.Max(x => x)" })
        {
            var outcome = Read(call, "IEnumerable<T> e", "", null, ("<T>", ""));
            Harness.Require(outcome is PlanOutOfScope { Why: var reason } && reason.Contains("type parameter", StringComparison.Ordinal), $"{call} over a type parameter was not refused for it: {(outcome as PlanOutOfScope)?.Why}");
        }
        Harness.Require(Why("a.AsQueryable().Count()").Contains("not a call of framework LINQ", StringComparison.Ordinal), "a Queryable call is not framework LINQ over enumerables");
        foreach (var generator in new[] { "Enumerable.Range(0, 3)", "Enumerable.Repeat(1, 3)", "Enumerable.Empty<int>()" })
            Harness.Require(Why(generator + ".Count()").Contains("no plan record", StringComparison.Ordinal), generator + " is a source with no plan record, so the old planner keeps its range and repeat loops");
    }

    internal static void Slots()
    {
        var inlined = Set("a.Where(x => x > limit).Select(x => x + limit).Count()").Outer;
        var plan = inlined.Plan;
        Harness.Require(plan.Captures.Length == 1 && plan.Captures[0] is { Name: "__c0", Argument: "limit", Type.Display: "int" }, "one capture, shared by both lambdas: " + string.Join(",", plan.Captures));
        Harness.Require(inlined.Arguments.Select(Text).SequenceEqual(["a", "limit"]), "the call passes the source then the capture: " + string.Join(" | ", inlined.Arguments.Select(Text)));
        Harness.Require(((WhereOp)plan.Operators[0]).Predicate.Inline is Neemle.LinqLite.Core.Code.TextFragment { Text: var text } && text.Contains("__arg0(", StringComparison.Ordinal), "the predicate is a local function named after its slot");
        var kept = Set("a.Where(x => a.Any(y => y == x)).Count()").Outer;
        Harness.Require(((WhereOp)kept.Plan.Operators[0]).Predicate.Inline == null && kept.Arguments.Select(Text).SequenceEqual(["a", "x => a.Any(y => y == x)"]), "a lambda that cannot move stays a delegate and the call passes it: " + string.Join(" | ", kept.Arguments.Select(Text)));
        var delegates = Set("a.Where(x => x > limit).ElementAt(limit)", options: new ReadOptions(InlineLambdas: false)).Outer;
        Harness.Require(delegates.Plan.Captures.IsEmpty && ((WhereOp)delegates.Plan.Operators[0]).Predicate.Inline == null && delegates.Arguments.Select(Text).SequenceEqual(["a", "limit", "x => x > limit"]), "the delegates policy inlines nothing: " + string.Join(" | ", delegates.Arguments.Select(Text)));
        var mixed = Set("a.Where(x => x > limit).Where(x => a.Any(y => y == x)).Select(x => x - limit).ElementAt(limit * 2)").Outer;
        Harness.Require(mixed.Arguments.Select(Text).SequenceEqual(["a", "limit * 2", "limit", "x => a.Any(y => y == x)"]), "the order is source, values, captures, delegates: " + string.Join(" | ", mixed.Arguments.Select(Text)));
        var notInt = Set("a.Where(x => x * 3 > 6).Count()").Outer.Plan.Operators[0];
        Harness.Require(((WhereOp)notInt).Predicate.Fact is IntPredicate, "the fact of a pure int predicate is kept in the slot");
        var impure = Set("a.Where(x => Bump(x) > 1).Count()", members: "private static int Bump(int x) => x;").Outer.Plan.Operators[0];
        Harness.Require(((WhereOp)impure).Predicate.Fact is NotApplied, "a call is no fact");
    }

    internal static void Nested()
    {
        var set = Set("a.Where(x => x > 1).ToArray().Select(x => x + 1).Count()");
        Harness.Require(set.Units.Length == 2 && set.Units[0].Site == SiteId.Nested(new SiteId(7), 1) && set.Units[1].Site == new SiteId(7), "the inner unit comes first with a nested id: " + string.Join(",", set.Units.Select(u => u.Site)));
        Harness.Require(set.Units[0].Plan.Terminal is ToArrayT && set.Units[0].Plan.Source is ArraySource, "the inner terminal is ToArray over the array");
        Harness.Require(set.Outer.Plan.Source is ArraySource && set.Outer.Arguments[0] is UnitResultArgument { Unit: var inner } && inner == set.Units[0].Site, "the outer source is the array the inner unit makes, passed as its call");
        var twice = Set("a.Where(x => x > 1).ToArray().Where(x => x < 9).ToList().Select(x => x + 1).Count()");
        Harness.Require(twice.Units.Length == 3 && twice.Units.Select(u => u.Site).Distinct().Count() == 3 && twice.Units[0].Plan.Terminal is ToArrayT && twice.Units[1].Plan.Terminal is ToListT && twice.Outer.Plan.Source is ListSource, "two nested terminals give three units, inner first, each class from its static type");
        Harness.Require(twice.Units[0].Site.IsNested && twice.Units[1].Site.IsNested && !twice.Outer.Site.IsNested, "only the inner ones are nested");
        Harness.Require(Why("a.Select(x => x).ToLookup(x => x).Where(x => x.Key > 1).Count()").Contains("ToLookup", StringComparison.Ordinal), "a nested terminal without a plan record is out of scope with its name");
        var compiled = SiteCompiler.CompileAll(set);
        Harness.Require(compiled.Compiled && compiled.Units.Length == 2 && compiled.Failure == null, "both units compile");
        var declined = SiteCompiler.CompileAll(Set("s.Where(x => x > 1).ToArray().Select(x => x + 1).Count()", "ICollection<int> s"));
        Harness.Require(!declined.Compiled && declined.Units.Length == 1 && declined.Failure is Declined, "a declined inner unit declines the set and the outer is not compiled");
        var replaced = Set("a.ToArray().Select(x => x + 1).Count()", options: new ReadOptions(OverriddenText: node => node.ToString() == "a.ToArray()" ? "Prepared(a)" : null));
        Harness.Require(replaced.Units.Length == 1 && replaced.Outer.Arguments[0] is TextArgument { Text: "Prepared(a)" } && replaced.Outer.Plan.Source is ArraySource, "a node the old planner rewrote is the source text of the plan, its class from its static type");
    }

    internal static void TypeParameters()
    {
        var plan = Set("s.Where(x => x != null).Select(x => x).ToArray()", "T[] s", generic: ("<T>", "where T : class, IComparable<T>, new()")).Outer.Plan;
        Harness.Require(plan.Source is ArraySource { Element: { Display: "T", IsTypeParameter: true } }, "the element is the type parameter, by name: " + plan.Source);
        Harness.Require(plan.TypeParameters.Length == 1 && plan.TypeParameters[0].Name == "T" && plan.TypeParameters[0].Constraints.SequenceEqual(["class", "global::System.IComparable<T>", "new()"]), "the constraints are repeated: " + string.Join(";", plan.TypeParameters.SelectMany(p => p.Constraints)));
        var unmanaged = Set("s.Count()", "T[] s", generic: ("<T>", "where T : unmanaged")).Outer.Plan;
        Harness.Require(unmanaged.TypeParameters[0].Constraints.SequenceEqual(["unmanaged"]), "unmanaged");
        var notnull = Set("s.Count()", "T[] s", generic: ("<T, U>", "where T : notnull where U : struct")).Outer.Plan;
        Harness.Require(notnull.TypeParameters.Length == 1 && notnull.TypeParameters[0].Constraints.SequenceEqual(["notnull"]), "only the type parameters the chain names are repeated");
        var related = Set("s.Select(x => ts).Count()", "T[] s, U ts", generic: ("<T, U>", "where U : IEquatable<T>")).Outer.Plan;
        Harness.Require(related.TypeParameters.Select(p => p.Name).OrderBy(n => n).SequenceEqual(["T", "U"]) || related.TypeParameters.Select(p => p.Name).SequenceEqual(["U", "T"]), "a type parameter named by a constraint is repeated: " + string.Join(",", related.TypeParameters.Select(p => p.Name)));
        var anonymous = Set("a.Select(x => new { A = x, B = x + 1 }).Where(p => p.A > 1).Select(p => p.B).Count()").Outer.Plan;
        Harness.Require(anonymous.TypeParameters.Length == 1 && anonymous.TypeParameters[0] is { Name: "__LinqLiteAnon0", Constraints: ["class"] }, "an anonymous type is a synthetic class type parameter: " + string.Join(",", anonymous.TypeParameters.Select(p => p.Name)));
        Harness.Require(((WhereOp)anonymous.Operators[1]).Predicate.Input.Display == "__LinqLiteAnon0", "the element of the Where is the synthetic parameter");
        var program = SiteCompiler.Compile(anonymous) as Compiled;
        Harness.Require(program != null && program.Program.TypeParameters.Length == 1 && program.Program.TypeParameters[0].Name == "__LinqLiteAnon0", "the program repeats the type parameters");
        Harness.Require(Why("s.Where(x => true).Count()", "List<Hidden> s").Contains("cannot be named", StringComparison.Ordinal), "a private type cannot be named from the helper");
    }

    internal static void Checked()
    {
        Harness.Require(!Set("a.Count()").Outer.Plan.Context.Checked, "the default is unchecked");
        Harness.Require(Set("a.Count()", checkedArithmetic: true).Outer.Plan.Context.Checked, "the project option makes it checked");
        foreach (var (around, expected) in new[] { ("checked($)", true), ("unchecked($)", false) })
        {
            var (root, compilation) = Compile("a.Count()", "int[] a, int limit", around: around);
            var read = (PlanRead)PlanReader.Read(root, compilation.Model, new SiteId(1));
            Harness.Require(read.Set.Outer.Plan.Context.Checked == expected, around);
            var (projectRoot, projectCompilation) = Compile("a.Count()", "int[] a, int limit", checkedArithmetic: true, around: around);
            Harness.Require(((PlanRead)PlanReader.Read(projectRoot, projectCompilation.Model, new SiteId(1))).Set.Outer.Plan.Context.Checked == expected, around + " under the project option");
        }
    }

    internal static void DryRunChain()
    {
        var (root, compilation) = Compile("a.Where(x => x > 1).Select(x => x + 1).ToArray()", "int[] a, int limit");
        var units = DryRun.Run(root, compilation.Model, new SiteId(3));
        Harness.Require(units.Length == 1 && units[0].Status == "Compiled" && units[0].Chain == "int [] > ArrayWhereIterator > ArrayWhereSelectIterator" && DryRun.FieldName == "bclChain", "the class chain of the site: " + string.Join(";", units.Select(u => u.Chain)));
        var (listRoot, listCompilation) = Compile("s.Select(x => x + 1).Where(x => x > 1).Count()", "List<int> s");
        Harness.Require(DryRun.Run(listRoot, listCompilation.Model, new SiteId(4))[0].Chain == "int List > ListSelectIterator > IEnumerableWhereIterator", "a Where over a Select is a Where over the iterator");
        var (declinedRoot, declinedCompilation) = Compile("s.Select(x => x + 1).Any()", "IEnumerable<int> s");
        var declined = DryRun.Run(declinedRoot, declinedCompilation.Model, new SiteId(5))[0];
        Harness.Require(declined.Status == "Declined" && declined.Chain == "int IEnumerable > IEnumerableSelectIterator" && declined.Reason!.Contains("Select.SpeedOpt.cs", StringComparison.Ordinal), "a declined site still names the chain and the BCL file: " + declined);
        var (otherRoot, otherCompilation) = Compile("a.Skip(1).Count()", "int[] a, int limit");
        var other = DryRun.Run(otherRoot, otherCompilation.Model, new SiteId(6))[0];
        Harness.Require(other.Status == "OutOfScope" && other.Reason!.Contains("Skip", StringComparison.Ordinal), "a chain the front does not model is out of scope: " + other);
        var (nestedRoot, nestedCompilation) = Compile("a.Where(x => x > 1).ToArray().Select(x => x + 1).Count()", "int[] a, int limit");
        var nested = DryRun.Run(nestedRoot, nestedCompilation.Model, new SiteId(8));
        Harness.Require(nested.Length == 2 && nested[0].Site.IsNested && nested[0].Chain == "int [] > ArrayWhereIterator" && nested[1].Chain == "int [] > ArraySelectIterator", "one entry per unit, inner first: " + string.Join(" / ", nested.Select(u => u.Chain)));
    }
}

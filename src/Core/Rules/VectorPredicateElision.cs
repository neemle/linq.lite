// The vector elision of docs/design-stage-composition.md, 3.5 and 3.6, the successor of the planner's QueryPlanner.Vector.cs. The loops over an int array that the BCL runs one element at a time (Count.cs, AnyAll.cs and First.cs: TryGetSpan, then a span loop that
// calls the predicate per element, in order) are written a vector at a time when the predicate is plain int arithmetic and comparison; the elements that do not fill a vector, and a machine without vectors, run the scalar loop with the same expression.
using System.Collections.Immutable;
using System.Globalization;
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Rules;

/// <summary>
/// The Core rule of the vector elision. It reads the plan, never syntax: the source is a rank-1 int array, the arithmetic is unchecked, the terminal is Count, Any, All, First or FirstOrDefault with exactly one predicate (on the terminal, or one Where in front of a
/// terminal without one, but not All), and the predicate carries an <see cref="IntPredicate"/> fact. Such a predicate is pure by construction (no call, no division, no checked arithmetic, no write), so it cannot throw, has no effect, and gives the same value for an
/// element however many lanes are computed together: the answer, the exceptions and every lambda call that the BCL's loop would make are the same, and nothing else is observable.
/// </summary>
internal static class VectorPredicateElision
{
    /// <summary>The justification of the elision: what is unobservable, as the evidence lists it.</summary>
    internal const string Justification = "the predicate is plain int arithmetic and comparison (no call, no division, no checked arithmetic, no write): it cannot throw and has no effect, so evaluating its lanes a vector at a time gives the answer of the BCL's span loop";

    /// <summary>Off in the tests that compare the elided program with the one the ladders make.</summary>
    internal static bool Enabled { get; set; } = true;

    /// <summary>The program of the elision, and the variables the call passes after the source (the captured ints, as the fact names them) in place of the plan's own captures and delegates.</summary>
    internal sealed record Applied(Program Program, ImmutableArray<string> Captures);

    private static readonly TypeRef IntType = AnswerContext.Int;
    private static readonly TypeRef VectorType = new(RuntimeNames.VectorOfInt);

    /// <summary>The elision of the plan, or null with the reason it does not apply when the plan has the shape of 3.6 but its predicate has no fact (null reason for a plan of another shape, which is not worth a line of evidence).</summary>
    internal static Applied? TryApply(QueryPlan plan, out string? notApplied)
    {
        notApplied = null;
        if (!Enabled || plan.Source is not ArraySource { Element.Display: "int" } || plan.Context.Checked) return null;
        var predicate = PredicateOf(plan);
        if (predicate == null) return null;
        if (predicate.Fact is not IntPredicate fact)
        {
            if (predicate.Fact is NotApplied reason) notApplied = "vector not applied (" + reason.Reason + ")";
            return null;
        }
        return Build(plan, fact);
    }

    // The one predicate: on the terminal with no operator, or the one Where in front of a terminal that has none (not All).
    private static LambdaSlot? PredicateOf(QueryPlan plan) => plan.Operators.Length switch
    {
        0 => plan.Terminal switch { CountT { Long: false } t => t.Predicate, AnyT t => t.Predicate, AllT t => t.Predicate, FirstT t => t.Predicate, _ => null },
        1 when plan.Operators[0] is WhereOp where => plan.Terminal switch { CountT { Predicate: null, Long: false } or AnyT { Predicate: null } or FirstT { Predicate: null } => where.Predicate, _ => null },
        _ => null,
    };

    private static Applied Build(QueryPlan plan, IntPredicate fact)
    {
        var builder = new ProgramBuilder();
        var source = builder.AddParameter("source", new TypeRef("int[]"));
        var captures = fact.Captures.Select((_, index) => builder.AddParameter("__c" + index.ToString(CultureInfo.InvariantCulture), IntType, exact: true)).ToList();
        var terminal = plan.Terminal;
        var viaWhere = plan.Operators.Length == 1;
        var returns = terminal is CountT or FirstT ? IntType : AnswerContext.Bool;

        var n = builder.NewLocal("n", IntType);
        var i = builder.NewLocal("i", IntType);
        var count = terminal is CountT ? builder.NewLocal("count", IntType) : null;
        var width = builder.NewLocal("w", IntType);
        var lane = builder.NewLocal("v", VectorType);
        var element = builder.NewLocal("x", IntType);
        var sourceRef = new ParameterRef(source);
        Expr I() => new LocalRef(i);
        Expr N() => new LocalRef(n);
        Expr W() => new LocalRef(width);

        // The same tree twice: as scalar nodes over the element, and as vector nodes over the lane, with the constants and the captures broadcast once before the loop.
        var constants = new Dictionary<int, LocalVar>();
        var captureLanes = captures.Select((_, index) => builder.NewLocal("b" + index.ToString(CultureInfo.InvariantCulture), VectorType)).ToList();
        var folded = Fold(fact.Body);
        var mask = new VectorTree(builder, new LocalRef(lane), constants, captureLanes).Bool(folded);
        var test = new ScalarTree(new LocalRef(element), captures).Bool(folded);
        var broadcasts = new List<Stmt>();
        foreach (var pair in constants.OrderBy(c => c.Value.Id)) broadcasts.Add(builder.DeclareLocal(pair.Value, new VecBroadcast(new IntConst(pair.Key))));
        for (var c = 0; c < captures.Count; c++) broadcasts.Add(builder.DeclareLocal(captureLanes[c], new VecBroadcast(new ParameterRef(captures[c]))));

        var body = new List<Stmt> { builder.DeclareLocal(n, new ReadCount(sourceRef, SourceKind.Array)), builder.DeclareLocal(i, new IntConst(0)) };
        if (count != null) body.Add(builder.DeclareLocal(count, new IntConst(0)));

        // The vector loop, only on a machine with hardware vectors and an array of at least one vector.
        var vectorLevel = builder.NewLevel();
        var blockLoop = new List<Stmt> { builder.DeclareLocal(lane, new VecLoad(sourceRef, I())) };
        LocalVar? accumulator = null;
        switch (terminal)
        {
            case CountT:
                accumulator = builder.NewLocal("acc", VectorType);
                blockLoop.Add(new Assign(accumulator, new VecBinary(VecBinaryOp.Subtract, new LocalRef(accumulator), mask)));
                break;
            case AnyT:
                blockLoop.Add(new If(Not(new VecEqualsAll(mask, new VecConstant(VecConstantKind.Zero))), [new Return(new BoolConst(true))], []));
                break;
            case AllT:
                blockLoop.Add(new If(Not(new VecEqualsAll(mask, new VecConstant(VecConstantKind.AllBitsSet))), [builder.NewEdge(EdgeKind.Stop, vectorLevel)], []));
                break;
            default:
                // First, FirstOrDefault: the vector loop only finds the block that holds the first match; the scalar loop then walks that block and finds the element itself.
                blockLoop.Add(new If(Not(new VecEqualsAll(mask, new VecConstant(VecConstantKind.Zero))), [builder.NewEdge(EdgeKind.Stop, vectorLevel)], []));
                break;
        }
        blockLoop.Add(new Assign(i, new Binary(BinaryOp.Add, I(), W())));
        var block = new List<Stmt>(broadcasts) { builder.DeclareLocal(width, new VecInfo(VecInfoKind.Width)) };
        if (accumulator != null) block.Add(builder.DeclareLocal(accumulator, new VecConstant(VecConstantKind.Zero)));
        block.Add(new WhileLoop(vectorLevel, new Binary(BinaryOp.LessOrEqual, I(), new Binary(BinaryOp.Subtract, N(), W())), [.. blockLoop]));
        if (accumulator != null) block.Add(new Assign(count!, new VecSum(new LocalRef(accumulator))));
        var usable = new Binary(BinaryOp.And, new VecInfo(VecInfoKind.IsHardwareAccelerated), new Binary(BinaryOp.GreaterOrEqual, N(), new VecInfo(VecInfoKind.Width)));
        body.Add(new If(usable, [.. block], []));

        // The scalar loop from where the vector loop stopped, with the same expression.
        var scalarStep = new List<Stmt> { builder.DeclareLocal(element, new ReadAt(sourceRef, I(), SourceKind.Array)) };
        Stmt after;
        switch (terminal)
        {
            case CountT:
                scalarStep.Add(new If(test, [new Assign(count!, new Binary(BinaryOp.Add, new LocalRef(count!), new IntConst(1)))], []));
                after = new Return(new LocalRef(count!));
                break;
            case AnyT:
                scalarStep.Add(new If(test, [new Return(new BoolConst(true))], []));
                after = new Return(new BoolConst(false));
                break;
            case AllT:
                scalarStep.Add(new If(Not(test), [new Return(new BoolConst(false))], []));
                after = new Return(new BoolConst(true));
                break;
            default:
                scalarStep.Add(new If(test, [new Return(new LocalRef(element))], []));
                after = ((FirstT)terminal).OrDefault ? new Return(new DefaultOf(IntType)) : new Throw(viaWhere ? ThrowKind.NoElements : ThrowKind.NoMatch, null);
                break;
        }
        scalarStep.Add(new Assign(i, new Binary(BinaryOp.Add, I(), new IntConst(1))));
        body.Add(new WhileLoop(builder.NewLevel(), new Binary(BinaryOp.Less, I(), N()), [.. scalarStep]));
        body.Add(after);

        var program = builder.Build(returns, [new NullCheck(sourceRef, "source")], body);
        return new Applied(program, fact.Captures);
    }

    // An operation on constants is one constant, as the front folds it: the C# compiler refuses a constant expression that overflows even in an unchecked context, and the vector code broadcasts one value instead of computing it per lane.
    private static BoolExpr Fold(BoolExpr e) => e switch
    {
        BoolNot not => new BoolNot(Fold(not.Operand)),
        BoolBinary binary => new BoolBinary(binary.Op, Fold(binary.Left), Fold(binary.Right)),
        BoolCompare compare => new BoolCompare(compare.Op, Fold(compare.Left), Fold(compare.Right)),
        _ => e,
    };

    private static IntExpr Fold(IntExpr e)
    {
        switch (e)
        {
            case IntUnary unary:
                return Fold(unary.Operand) is IntConstant c ? new IntConstant(unary.Op == IntUnaryOp.Negate ? unchecked(-c.Value) : ~c.Value) : new IntUnary(unary.Op, Fold(unary.Operand));
            case IntShift shift:
                return Fold(shift.Operand) is IntConstant s ? new IntConstant(shift.Op == ShiftOp.ShiftLeft ? s.Value << shift.Count : s.Value >> shift.Count) : new IntShift(shift.Op, Fold(shift.Operand), shift.Count);
            case IntBinary binary:
                var (left, right) = (Fold(binary.Left), Fold(binary.Right));
                if (left is not IntConstant l || right is not IntConstant r) return new IntBinary(binary.Op, left, right);
                return new IntConstant(unchecked(binary.Op switch
                {
                    IntBinaryOp.Add => l.Value + r.Value,
                    IntBinaryOp.Subtract => l.Value - r.Value,
                    IntBinaryOp.Multiply => l.Value * r.Value,
                    IntBinaryOp.And => l.Value & r.Value,
                    IntBinaryOp.Or => l.Value | r.Value,
                    _ => l.Value ^ r.Value,
                }));
            case IntSelect select:
                return new IntSelect(Fold(select.Condition), Fold(select.WhenTrue), Fold(select.WhenFalse));
            default:
                return e;
        }
    }

    private static Expr Not(Expr operand) => new Unary(UnaryOp.Not, operand);

    // The fact as scalar nodes. A bool operator is the short circuit one: the operands have no effect and cannot throw, so the circuit is not observable.
    private sealed class ScalarTree(Expr element, IReadOnlyList<Parameter> captures)
    {
        internal Expr Bool(BoolExpr e) => e switch
        {
            BoolNot not => Not(Bool(not.Operand)),
            BoolBinary binary => new Binary(binary.Op == BoolOp.And ? BinaryOp.And : BinaryOp.Or, Bool(binary.Left), Bool(binary.Right)),
            BoolCompare compare => new Binary(Compare(compare.Op), Int(compare.Left), Int(compare.Right)),
            _ => throw new InvalidOperationException("an unknown bool node of a predicate fact"),
        };

        private static BinaryOp Compare(CompareOp op) => op switch
        {
            CompareOp.Less => BinaryOp.Less,
            CompareOp.Greater => BinaryOp.Greater,
            CompareOp.LessOrEqual => BinaryOp.LessOrEqual,
            CompareOp.GreaterOrEqual => BinaryOp.GreaterOrEqual,
            CompareOp.Equal => BinaryOp.Equal,
            _ => BinaryOp.NotEqual,
        };

        internal Expr Int(IntExpr e) => e switch
        {
            IntElement => element,
            IntConstant constant => new IntConst(constant.Value),
            IntCapture capture => new ParameterRef(captures[capture.Index]),
            IntUnary unary => new Unary(unary.Op == IntUnaryOp.Negate ? UnaryOp.Negate : UnaryOp.Complement, Int(unary.Operand)),
            IntBinary binary => new Binary(BinaryOf(binary.Op), Int(binary.Left), Int(binary.Right)),
            IntShift shift => new Binary(shift.Op == ShiftOp.ShiftLeft ? BinaryOp.ShiftLeft : BinaryOp.ShiftRight, Int(shift.Operand), new IntConst(shift.Count)),
            IntSelect select => new Conditional(Bool(select.Condition), Int(select.WhenTrue), Int(select.WhenFalse)),
            _ => throw new InvalidOperationException("an unknown int node of a predicate fact"),
        };

        private static BinaryOp BinaryOf(IntBinaryOp op) => op switch
        {
            IntBinaryOp.Add => BinaryOp.Add,
            IntBinaryOp.Subtract => BinaryOp.Subtract,
            IntBinaryOp.Multiply => BinaryOp.Multiply,
            IntBinaryOp.And => BinaryOp.BitAnd,
            IntBinaryOp.Or => BinaryOp.BitOr,
            _ => BinaryOp.BitXor,
        };
    }

    // The fact as vector nodes: an int is a vector of ints, a bool a mask (all bits of a lane set where it holds, zero where it does not), so `!` is the complement and `&&`, `||` are `&`, `|`.
    private sealed class VectorTree(ProgramBuilder builder, Expr lane, Dictionary<int, LocalVar> constants, IReadOnlyList<LocalVar> captureLanes)
    {
        internal Expr Bool(BoolExpr e) => e switch
        {
            BoolNot not => new VecUnary(VecUnaryOp.Complement, Bool(not.Operand)),
            BoolBinary binary => new VecBinary(binary.Op == BoolOp.And ? VecBinaryOp.And : VecBinaryOp.Or, Bool(binary.Left), Bool(binary.Right)),
            BoolCompare compare => Compare(compare),
            _ => throw new InvalidOperationException("an unknown bool node of a predicate fact"),
        };

        private Expr Compare(BoolCompare compare)
        {
            var left = Int(compare.Left);
            var right = Int(compare.Right);
            return compare.Op switch
            {
                CompareOp.Less => new VecBinary(VecBinaryOp.Less, left, right),
                CompareOp.Greater => new VecBinary(VecBinaryOp.Greater, left, right),
                CompareOp.LessOrEqual => new VecBinary(VecBinaryOp.LessOrEqual, left, right),
                CompareOp.GreaterOrEqual => new VecBinary(VecBinaryOp.GreaterOrEqual, left, right),
                CompareOp.Equal => new VecBinary(VecBinaryOp.Equal, left, right),
                _ => new VecUnary(VecUnaryOp.Complement, new VecBinary(VecBinaryOp.Equal, left, right)),
            };
        }

        internal Expr Int(IntExpr e) => e switch
        {
            IntElement => lane,
            IntConstant constant => Constant(constant.Value),
            IntCapture capture => new LocalRef(captureLanes[capture.Index]),
            IntUnary unary => new VecUnary(unary.Op == IntUnaryOp.Negate ? VecUnaryOp.Negate : VecUnaryOp.Complement, Int(unary.Operand)),
            IntBinary binary => new VecBinary(BinaryOf(binary.Op), Int(binary.Left), Int(binary.Right)),
            IntShift shift => new VecShift(shift.Op == ShiftOp.ShiftLeft, Int(shift.Operand), shift.Count),
            IntSelect select => new VecSelect(Bool(select.Condition), Int(select.WhenTrue), Int(select.WhenFalse)),
            _ => throw new InvalidOperationException("an unknown int node of a predicate fact"),
        };

        private static VecBinaryOp BinaryOf(IntBinaryOp op) => op switch
        {
            IntBinaryOp.Add => VecBinaryOp.Add,
            IntBinaryOp.Subtract => VecBinaryOp.Subtract,
            IntBinaryOp.Multiply => VecBinaryOp.Multiply,
            IntBinaryOp.And => VecBinaryOp.And,
            IntBinaryOp.Or => VecBinaryOp.Or,
            _ => VecBinaryOp.Xor,
        };

        private Expr Constant(int value)
        {
            if (!constants.TryGetValue(value, out var local)) constants[value] = local = builder.NewLocal("k" + constants.Count.ToString(CultureInfo.InvariantCulture), VectorType);
            return new LocalRef(local);
        }
    }
}

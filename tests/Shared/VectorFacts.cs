using Neemle.LinqLite.Core.Plan;

// The predicate facts of docs/design-stage-composition.md, 3.6, as the tests of the vector elision need them: a deterministic generator of fact trees over every node of the fact (so the elision is checked on shapes nobody wrote by hand), and an evaluator of a
// tree that is written here, independently of the rule, with the arithmetic of unchecked int.
internal static class VectorFacts
{
    internal static readonly int[] Pool = [0, 1, -1, 2, 3, 7, 100, -100, 65536, int.MaxValue, int.MinValue, int.MaxValue - 1, int.MinValue + 1];

    internal sealed record Generated(IntPredicate Fact, int[] Captures);

    /// <summary>The trees: a few fixed ones for the shapes that matter by name, then the generated ones.</summary>
    internal static IEnumerable<Generated> All(int generated)
    {
        var element = new IntElement();
        yield return new Generated(new IntPredicate(new BoolCompare(CompareOp.Greater, element, new IntConstant(3)), []), []);
        yield return new Generated(new IntPredicate(new BoolCompare(CompareOp.Less, new IntCapture(0), element), ["limit"]), [20]);
        yield return new Generated(new IntPredicate(new BoolBinary(BoolOp.And, new BoolCompare(CompareOp.Greater, element, new IntCapture(0)), new BoolCompare(CompareOp.Less, element, new IntCapture(1))), ["low", "high"]), [-30, 45]);
        yield return new Generated(new IntPredicate(new BoolNot(new BoolCompare(CompareOp.Equal, new IntBinary(IntBinaryOp.And, element, new IntConstant(1)), new IntConstant(0))), []), []);
        yield return new Generated(new IntPredicate(new BoolCompare(CompareOp.NotEqual, new IntShift(ShiftOp.ShiftRight, element, 31), new IntConstant(0)), []), []);
        yield return new Generated(new IntPredicate(new BoolCompare(CompareOp.GreaterOrEqual, element, new IntConstant(int.MinValue)), []), []);
        yield return new Generated(new IntPredicate(new BoolCompare(CompareOp.Less, new IntBinary(IntBinaryOp.Add, element, new IntConstant(int.MaxValue)), new IntConstant(0)), []), []);
        for (var seed = 1; seed <= generated; seed++)
        {
            var random = new Random(seed * 7919);
            var captures = random.Next(0, 3);
            var body = Bool(random, random.Next(1, 4), captures);
            yield return new Generated(new IntPredicate(body, [.. Enumerable.Range(0, captures).Select(c => "c" + c)]), [.. Enumerable.Range(0, captures).Select(_ => Pool[random.Next(Pool.Length)])]);
        }
    }

    private static BoolExpr Bool(Random random, int depth, int captures)
    {
        if (depth == 0 || random.Next(5) == 0)
        {
            // Two equal sides would be a warning of the C# compiler (CS1718), which the compile test of the helpers does not allow; the generator makes the other side again.
            var left = Int(random, depth, captures);
            var right = Int(random, depth, captures);
            while (left.Equals(right) || !Variable(left) && !Variable(right)) right = Int(random, depth, captures);
            return new BoolCompare((CompareOp)random.Next(6), left, right);
        }
        return random.Next(5) switch
        {
            0 => new BoolNot(Bool(random, depth - 1, captures)),
            1 or 2 => new BoolBinary(BoolOp.And, Bool(random, depth - 1, captures), Bool(random, depth - 1, captures)),
            _ => new BoolBinary(BoolOp.Or, Bool(random, depth - 1, captures), Bool(random, depth - 1, captures)),
        };
    }

    // Whether the value depends on the element or a capture: a comparison of two constants is folded by the C# compiler and the branch it decides is unreachable (CS0162).
    private static bool Variable(IntExpr e) => e switch
    {
        IntElement or IntCapture => true,
        IntUnary unary => Variable(unary.Operand),
        IntBinary binary => Variable(binary.Left) || Variable(binary.Right),
        IntShift shift => Variable(shift.Operand),
        IntSelect select => true,
        _ => false,
    };

    private static IntExpr Int(Random random, int depth, int captures)
    {
        if (depth <= 0 || random.Next(4) == 0)
            return random.Next(captures > 0 ? 4 : 3) switch
            {
                0 or 1 => new IntElement(),
                2 => new IntConstant(Pool[random.Next(Pool.Length)]),
                _ => new IntCapture(random.Next(captures)),
            };
        return random.Next(5) switch
        {
            0 => new IntUnary((IntUnaryOp)random.Next(2), Int(random, depth - 1, captures)),
            1 or 2 => new IntBinary((IntBinaryOp)random.Next(6), Int(random, depth - 1, captures), Int(random, depth - 1, captures)),
            3 => new IntShift((ShiftOp)random.Next(2), Int(random, depth - 1, captures), new[] { 0, 1, 5, 16, 31 }[random.Next(5)]),
            _ => new IntSelect(Bool(random, depth - 1, captures), Int(random, depth - 1, captures), Int(random, depth - 1, captures)),
        };
    }

    internal static bool Eval(BoolExpr e, int x, int[] captures) => e switch
    {
        BoolNot not => !Eval(not.Operand, x, captures),
        BoolBinary { Op: BoolOp.And } binary => Eval(binary.Left, x, captures) & Eval(binary.Right, x, captures),
        BoolBinary binary => Eval(binary.Left, x, captures) | Eval(binary.Right, x, captures),
        BoolCompare compare => Compare(compare.Op, Eval(compare.Left, x, captures), Eval(compare.Right, x, captures)),
        _ => throw new InvalidOperationException("unknown bool node"),
    };

    private static bool Compare(CompareOp op, int l, int r) => op switch
    {
        CompareOp.Less => l < r,
        CompareOp.Greater => l > r,
        CompareOp.LessOrEqual => l <= r,
        CompareOp.GreaterOrEqual => l >= r,
        CompareOp.Equal => l == r,
        _ => l != r,
    };

    internal static int Eval(IntExpr e, int x, int[] captures) => unchecked(e switch
    {
        IntElement => x,
        IntConstant constant => constant.Value,
        IntCapture capture => captures[capture.Index],
        IntUnary { Op: IntUnaryOp.Negate } unary => -Eval(unary.Operand, x, captures),
        IntUnary unary => ~Eval(unary.Operand, x, captures),
        IntBinary binary => Binary(binary.Op, Eval(binary.Left, x, captures), Eval(binary.Right, x, captures)),
        IntShift { Op: ShiftOp.ShiftLeft } shift => Eval(shift.Operand, x, captures) << shift.Count,
        IntShift shift => Eval(shift.Operand, x, captures) >> shift.Count,
        IntSelect select => Eval(select.Condition, x, captures) ? Eval(select.WhenTrue, x, captures) : Eval(select.WhenFalse, x, captures),
        _ => throw new InvalidOperationException("unknown int node"),
    });

    private static int Binary(IntBinaryOp op, int l, int r) => unchecked(op switch
    {
        IntBinaryOp.Add => l + r,
        IntBinaryOp.Subtract => l - r,
        IntBinaryOp.Multiply => l * r,
        IntBinaryOp.And => l & r,
        IntBinaryOp.Or => l | r,
        _ => l ^ r,
    });

    /// <summary>Arrays of the lengths where the vector loop changes shape for a width: none, one, one short of a vector, a vector, one past it, and several vectors and a tail; the values are the edge values and the small ones around the constants of the trees.</summary>
    internal static IEnumerable<int[]> Arrays(int width, Random random)
    {
        foreach (var length in new[] { 0, 1, width - 1, width, width + 1, 2 * width + 3, 5 * width }.Where(l => l >= 0).Distinct())
        {
            var data = new int[length];
            for (var i = 0; i < length; i++) data[i] = random.Next(3) == 0 ? random.Next(-5, 12) : Pool[random.Next(Pool.Length)];
            yield return data;
        }
    }
}

using System.Globalization;
using Neemle.LinqLite.Core.Plan;

// The text of a predicate fact (docs/design-stage-composition.md, 3.6) for the planner's string emission: the same tree printed as scalar C# and as a Vector<int> expression (ints are Vector<int>, bools are Vector<int> masks with all bits set or
// zero). Constants of the vector form are named in first-use order and broadcast by the helper before its loop; the captured ints are __c<i> (scalar) and __b<i> (broadcast). The vector form must be printed before it is used, as the
// constants are collected while it is printed.
internal sealed class IntPredicatePrinter
{
    private const string Vectors = "global::System.Numerics.Vector";

    // The constants of the vector form as (text, name), in first-use order.
    internal readonly List<(string Text, string Name)> Constants = [];

    internal string Scalar(BoolExpr expression) => Bool(expression, false);

    internal string Vector(BoolExpr expression) => Bool(expression, true);

    private string Bool(BoolExpr e, bool vector) => e switch
    {
        BoolNot not => vector ? "(~" + Bool(not.Operand, true) + ")" : "(!" + Bool(not.Operand, false) + ")",
        BoolBinary binary => BoolBinary(binary, vector),
        BoolCompare compare => Compare(compare, vector),
        _ => throw new InvalidOperationException("an unknown bool node of a predicate fact"),
    };

    private string BoolBinary(BoolBinary binary, bool vector)
    {
        var left = Bool(binary.Left, vector);
        var right = Bool(binary.Right, vector);
        var op = binary.Op == BoolOp.And ? (vector ? "&" : "&&") : (vector ? "|" : "||");
        return "(" + left + " " + op + " " + right + ")";
    }

    private string Compare(BoolCompare compare, bool vector)
    {
        var l = Int(compare.Left, vector);
        var r = Int(compare.Right, vector);
        if (!vector) return "(" + l + " " + CompareToken(compare.Op) + " " + r + ")";
        return compare.Op switch
        {
            CompareOp.Less => $"{Vectors}.LessThan({l}, {r})",
            CompareOp.Greater => $"{Vectors}.GreaterThan({l}, {r})",
            CompareOp.LessOrEqual => $"{Vectors}.LessThanOrEqual({l}, {r})",
            CompareOp.GreaterOrEqual => $"{Vectors}.GreaterThanOrEqual({l}, {r})",
            CompareOp.Equal => $"{Vectors}.Equals({l}, {r})",
            _ => $"(~{Vectors}.Equals({l}, {r}))",
        };
    }

    private static string CompareToken(CompareOp op) => op switch { CompareOp.Less => "<", CompareOp.Greater => ">", CompareOp.LessOrEqual => "<=", CompareOp.GreaterOrEqual => ">=", CompareOp.Equal => "==", _ => "!=" };

    private string Int(IntExpr e, bool vector) => e switch
    {
        IntElement => vector ? "__v" : "__x",
        IntConstant constant => Literal(constant.Value, vector),
        IntCapture capture => (vector ? "__b" : "__c") + capture.Index.ToString(CultureInfo.InvariantCulture),
        IntUnary unary => (unary.Op == IntUnaryOp.Negate ? "(-" : "(~") + Int(unary.Operand, vector) + ")",
        IntBinary binary => "(" + Int(binary.Left, vector) + " " + BinaryToken(binary.Op) + " " + Int(binary.Right, vector) + ")",
        IntShift shift => Shift(shift, vector),
        IntSelect select => Select(select, vector),
        _ => throw new InvalidOperationException("an unknown int node of a predicate fact"),
    };

    private static string BinaryToken(IntBinaryOp op) => op switch { IntBinaryOp.Add => "+", IntBinaryOp.Subtract => "-", IntBinaryOp.Multiply => "*", IntBinaryOp.And => "&", IntBinaryOp.Or => "|", _ => "^" };

    private string Shift(IntShift shift, bool vector)
    {
        var operand = Int(shift.Operand, vector);
        var count = shift.Count.ToString(CultureInfo.InvariantCulture);
        if (!vector) return "(" + operand + (shift.Op == ShiftOp.ShiftLeft ? " << " : " >> ") + count + ")";
        return $"{Vectors}.{(shift.Op == ShiftOp.ShiftLeft ? "ShiftLeft" : "ShiftRightArithmetic")}({operand}, {count})";
    }

    private string Select(IntSelect select, bool vector)
    {
        var condition = Bool(select.Condition, vector);
        var whenTrue = Int(select.WhenTrue, vector);
        var whenFalse = Int(select.WhenFalse, vector);
        return vector ? $"{Vectors}.ConditionalSelect({condition}, {whenTrue}, {whenFalse})" : $"({condition} ? {whenTrue} : {whenFalse})";
    }

    private string Literal(int value, bool vector)
    {
        var text = value == int.MinValue ? "int.MinValue" : value.ToString(CultureInfo.InvariantCulture);
        if (!vector) return value < 0 ? "(" + text + ")" : text;
        var existing = Constants.FindIndex(c => c.Text == text);
        if (existing >= 0) return Constants[existing].Name;
        var name = "__k" + Constants.Count.ToString(CultureInfo.InvariantCulture);
        Constants.Add((text, name));
        return name;
    }
}

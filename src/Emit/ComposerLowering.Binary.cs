using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    /// <summary>
    /// The arithmetic of a program is checked or unchecked as the program says, whatever context the host compiles in: a marked operation is wrapped in <c>checked</c> when the host is unchecked, and an unmarked one in
    /// <c>unchecked</c> when the host is checked.
    /// </summary>
    private CsExpression LowerBinary(Binary binary)
    {
        if (binary.Op == BinaryOp.UnsignedLess) return Cs.Binary(CsOperator.LessThan, AsUnsigned(Lower(binary.Left)), AsUnsigned(Lower(binary.Right)));
        var node = Cs.Binary(Operator(binary.Op), Lower(binary.Left), Lower(binary.Right));
        if (!IsArithmetic(binary.Op) || binary.Checked == options.Checked) return node;
        return new CsExpression(binary.Checked ? ExpressionKind.Checked : ExpressionKind.Unchecked, "", new[] { node });
    }

    private static CsExpression AsUnsigned(CsExpression value) => new(ExpressionKind.Cast, "", new[] { value }) { Type = Cs.RawType("uint") };

    private static bool IsArithmetic(BinaryOp op) => op is BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply;

    private static CsOperator Operator(BinaryOp op) => op switch
    {
        BinaryOp.Add => CsOperator.Add,
        BinaryOp.Subtract => CsOperator.Subtract,
        BinaryOp.Multiply => CsOperator.Multiply,
        BinaryOp.Divide => CsOperator.Divide,
        BinaryOp.Less => CsOperator.LessThan,
        BinaryOp.LessOrEqual => CsOperator.LessThanOrEqual,
        BinaryOp.Greater => CsOperator.GreaterThan,
        BinaryOp.GreaterOrEqual => CsOperator.GreaterThanOrEqual,
        BinaryOp.Equal => CsOperator.Equal,
        BinaryOp.NotEqual => CsOperator.NotEqual,
        BinaryOp.And => CsOperator.AndAlso,
        BinaryOp.Or => CsOperator.OrElse,
        BinaryOp.BitAnd => CsOperator.BitwiseAnd,
        BinaryOp.BitOr => CsOperator.BitwiseOr,
        BinaryOp.BitXor => CsOperator.ExclusiveOr,
        BinaryOp.ShiftLeft => CsOperator.LeftShift,
        BinaryOp.ShiftRight => CsOperator.RightShift,
        _ => throw new InvalidOperationException("the lowering has no operator for " + op),
    };
}

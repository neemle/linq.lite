using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

// The vector nodes of the language (docs/design-stage-composition.md, 3.6): each is one System.Numerics call or operator. The array is read through its data reference, so the helper checks the bounds itself (the loop condition) and the load does not.
public sealed partial class ComposerLowering
{
    private const string Numerics = "global::System.Numerics.";

    private static bool IsVector(Expr expression) => expression is VecLoad or VecBroadcast or VecConstant or VecInfo or VecUnary or VecBinary or VecShift or VecSelect or VecEqualsAll or VecSum;

    private CsExpression LowerVector(Expr expression) => expression switch
    {
        VecLoad load => LowerLoad(load),
        VecBroadcast broadcast => new CsExpression(ExpressionKind.New, "", new[] { Lower(broadcast.Value) }) { Type = Cs.RawType(RuntimeNames.VectorOfInt) },
        VecConstant constant => Cs.RawExpression(RuntimeNames.VectorOfInt + (constant.Kind == VecConstantKind.Zero ? ".Zero" : ".AllBitsSet")),
        VecInfo { Kind: VecInfoKind.Width } => Cs.RawExpression(RuntimeNames.VectorOfInt + ".Count"),
        VecInfo => Cs.RawExpression(Numerics + "Vector.IsHardwareAccelerated"),
        VecUnary unary => Cs.Unary(unary.Op == VecUnaryOp.Negate ? CsOperator.Negate : CsOperator.Complement, Lower(unary.Operand)),
        VecBinary binary => LowerVectorBinary(binary),
        VecShift shift => Cs.RawExpression(Numerics + (shift.Left ? "Vector.ShiftLeft" : "Vector.ShiftRightArithmetic")).Call(Lower(shift.Operand), Cs.Literal(shift.Count)),
        VecSelect select => Cs.RawExpression(Numerics + "Vector.ConditionalSelect").Call(Lower(select.Mask), Lower(select.WhenTrue), Lower(select.WhenFalse)),
        VecEqualsAll equal => Cs.RawExpression(Numerics + "Vector.EqualsAll").Call(Lower(equal.Left), Lower(equal.Right)),
        VecSum sum => Cs.RawExpression(Numerics + "Vector.Sum").Call(Lower(sum.Vector)),
        _ => throw new InvalidOperationException("the lowering has no case for the vector expression " + expression.ToString()),
    };

    // Vector.LoadUnsafe(ref MemoryMarshal.GetArrayDataReference(array), (nuint)index)
    private CsExpression LowerLoad(VecLoad load)
    {
        var reference = Cs.RawExpression("global::System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference").Call(Lower(load.Array));
        var index = new CsExpression(ExpressionKind.Cast, "", new[] { Lower(load.Index) }) { Type = Cs.RawType("nuint") };
        return Cs.RawExpression(Numerics + "Vector.LoadUnsafe").Call(new CsExpression(ExpressionKind.Argument, "", new[] { reference }) { ArgumentModifier = ArgumentModifier.Ref }, index);
    }

    private CsExpression LowerVectorBinary(VecBinary binary)
    {
        var left = Lower(binary.Left);
        var right = Lower(binary.Right);
        CsExpression Call(string name) => Cs.RawExpression(Numerics + "Vector." + name).Call(left, right);
        return binary.Op switch
        {
            VecBinaryOp.Add => Cs.Binary(CsOperator.Add, left, right),
            VecBinaryOp.Subtract => Cs.Binary(CsOperator.Subtract, left, right),
            VecBinaryOp.Multiply => Cs.Binary(CsOperator.Multiply, left, right),
            VecBinaryOp.And => Cs.Binary(CsOperator.BitwiseAnd, left, right),
            VecBinaryOp.Or => Cs.Binary(CsOperator.BitwiseOr, left, right),
            VecBinaryOp.Xor => Cs.Binary(CsOperator.ExclusiveOr, left, right),
            VecBinaryOp.Less => Call("LessThan"),
            VecBinaryOp.Greater => Call("GreaterThan"),
            VecBinaryOp.LessOrEqual => Call("LessThanOrEqual"),
            VecBinaryOp.GreaterOrEqual => Call("GreaterThanOrEqual"),
            _ => Call("Equals"),
        };
    }
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Roslyn;

public static partial class PredicateFacts
{
    private sealed partial class Reader
    {
        // An int-typed node. The constant folding comes first, as it did in the planner: a constant expression that is not a literal is one constant, however it is written.
        internal IntExpr? Int(ExpressionSyntax e)
        {
            if (Failure != null) return null;
            var type = model.GetTypeInfo(e).Type;
            if (!IsInt(type)) return Fail<IntExpr>(Describe(e, type));
            if (model.GetConstantValue(e) is { HasValue: true, Value: int constant } && e is not LiteralExpressionSyntax) return new IntConstant(constant);
            switch (e)
            {
                case ParenthesizedExpressionSyntax paren: return Int(paren.Expression);
                case LiteralExpressionSyntax { Token.Value: int literal }: return new IntConstant(literal);
                case IdentifierNameSyntax identifier: return Identifier(identifier);
                case PrefixUnaryExpressionSyntax unary: return IntUnaryNode(unary);
                case BinaryExpressionSyntax binary: return IntBinaryNode(binary);
                case ConditionalExpressionSyntax conditional: return Select(conditional);
                default: return Fail<IntExpr>(Describe(e, type));
            }
        }

        // A bool-typed node.
        internal BoolExpr? Bool(ExpressionSyntax e)
        {
            if (Failure != null) return null;
            var type = model.GetTypeInfo(e).Type;
            if (!IsBool(type)) return Fail<BoolExpr>(Describe(e, type));
            switch (e)
            {
                case ParenthesizedExpressionSyntax paren: return Bool(paren.Expression);
                case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression } not: return Bool(not.Operand) is { } operand ? new BoolNot(operand) : null;
                case BinaryExpressionSyntax binary: return BoolBinaryNode(binary);
                default: return Fail<BoolExpr>(Describe(e, type));
            }
        }

        private IntExpr? Identifier(IdentifierNameSyntax identifier)
        {
            var symbol = model.GetSymbolInfo(identifier).Symbol;
            if (symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } } && identifier.Identifier.ValueText == parameter)
            {
                MentionsElement = true;
                return new IntElement();
            }
            if (symbol is IParameterSymbol { RefKind: not RefKind.None } or ILocalSymbol { RefKind: not RefKind.None }) return Fail<IntExpr>("a ref, out or in capture");
            if (symbol is not (ILocalSymbol { IsConst: false } or IParameterSymbol)) return Fail<IntExpr>("an identifier that is not a local or a parameter of the enclosing method");
            return new IntCapture(CaptureIndex(identifier.Identifier.ValueText));
        }

        private IntExpr? IntUnaryNode(PrefixUnaryExpressionSyntax unary)
        {
            var op = unary.Kind() switch { SyntaxKind.UnaryMinusExpression => (IntUnaryOp?)IntUnaryOp.Negate, SyntaxKind.BitwiseNotExpression => IntUnaryOp.Complement, _ => null };
            if (op is not { } known) return Fail<IntExpr>(Describe(unary, null));
            return Int(unary.Operand) is { } operand ? new IntUnary(known, operand) : null;
        }

        private IntExpr? Select(ConditionalExpressionSyntax conditional)
        {
            var condition = Bool(conditional.Condition);
            var whenTrue = Int(conditional.WhenTrue);
            var whenFalse = Int(conditional.WhenFalse);
            return condition == null || whenTrue == null || whenFalse == null ? null : new IntSelect(condition, whenTrue, whenFalse);
        }

        private IntExpr? IntBinaryNode(BinaryExpressionSyntax binary)
        {
            if (model.GetSymbolInfo(binary).Symbol is not IMethodSymbol { MethodKind: MethodKind.BuiltinOperator }) return Fail<IntExpr>("an operator that is not the built-in operator");
            if (binary.Kind() is SyntaxKind.LeftShiftExpression or SyntaxKind.RightShiftExpression) return Shift(binary);
            IntBinaryOp? op = binary.Kind() switch
            {
                SyntaxKind.AddExpression => IntBinaryOp.Add,
                SyntaxKind.SubtractExpression => IntBinaryOp.Subtract,
                SyntaxKind.MultiplyExpression => IntBinaryOp.Multiply,
                SyntaxKind.BitwiseAndExpression => IntBinaryOp.And,
                SyntaxKind.BitwiseOrExpression => IntBinaryOp.Or,
                SyntaxKind.ExclusiveOrExpression => IntBinaryOp.Xor,
                _ => null,
            };
            if (op is not { } known) return Fail<IntExpr>(Describe(binary, null));
            var left = Int(binary.Left);
            var right = Int(binary.Right);
            return left == null || right == null ? null : new IntBinary(known, left, right);
        }

        private IntExpr? Shift(BinaryExpressionSyntax binary)
        {
            if (binary.Right is not LiteralExpressionSyntax { Token.Value: int count and >= 0 and < 32 }) return Fail<IntExpr>("a shift whose count is not a literal from 0 to 31");
            var op = binary.Kind() == SyntaxKind.LeftShiftExpression ? ShiftOp.ShiftLeft : ShiftOp.ShiftRight;
            return Int(binary.Left) is { } operand ? new IntShift(op, operand, count) : null;
        }

        private BoolExpr? BoolBinaryNode(BinaryExpressionSyntax binary)
        {
            var kind = binary.Kind();
            // && and || have no operator symbol in Roslyn (the operands are bools, so they are the built-in operators), and are a fact only when both operands are: an operand that is a call, an increment or any write has no node, so the whole predicate has no fact
            // and the short circuit stays what the BCL's loop runs. Two operands of the fact have no effect and cannot throw, so evaluating both is not observable and the short circuit need not be kept.
            if (kind is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression)
            {
                var shortLeft = Bool(binary.Left);
                var shortRight = Bool(binary.Right);
                return shortLeft == null || shortRight == null ? null : new BoolBinary(kind is SyntaxKind.LogicalAndExpression ? BoolOp.And : BoolOp.Or, shortLeft, shortRight);
            }
            if (model.GetSymbolInfo(binary).Symbol is not IMethodSymbol { MethodKind: MethodKind.BuiltinOperator }) return Fail<BoolExpr>("an operator that is not the built-in operator");
            if (kind is SyntaxKind.BitwiseAndExpression or SyntaxKind.BitwiseOrExpression)
            {
                var op = kind is SyntaxKind.BitwiseAndExpression ? BoolOp.And : BoolOp.Or;
                var left = Bool(binary.Left);
                var right = Bool(binary.Right);
                return left == null || right == null ? null : new BoolBinary(op, left, right);
            }
            CompareOp? compare = kind switch
            {
                SyntaxKind.LessThanExpression => CompareOp.Less,
                SyntaxKind.GreaterThanExpression => CompareOp.Greater,
                SyntaxKind.LessThanOrEqualExpression => CompareOp.LessOrEqual,
                SyntaxKind.GreaterThanOrEqualExpression => CompareOp.GreaterOrEqual,
                SyntaxKind.EqualsExpression => CompareOp.Equal,
                SyntaxKind.NotEqualsExpression => CompareOp.NotEqual,
                _ => null,
            };
            if (compare is not { } known) return Fail<BoolExpr>(Describe(binary, null));
            var l = Int(binary.Left);
            var r = Int(binary.Right);
            return l == null || r == null ? null : new BoolCompare(known, l, r);
        }

        // The reason a node has no place in the fact, in the front's own words.
        private static string Describe(ExpressionSyntax e, ITypeSymbol? type) => e.Kind() switch
        {
            SyntaxKind.InvocationExpression or SyntaxKind.ObjectCreationExpression => "a call",
            SyntaxKind.PreIncrementExpression or SyntaxKind.PostIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.PostDecrementExpression => "an increment or decrement",
            SyntaxKind.DivideExpression or SyntaxKind.ModuloExpression => "a division or remainder",
            SyntaxKind.CheckedExpression or SyntaxKind.UncheckedExpression => "checked arithmetic",
            SyntaxKind.CastExpression => "a conversion",
            SyntaxKind.SimpleMemberAccessExpression or SyntaxKind.ElementAccessExpression => "a member or element read",
            _ when e is AssignmentExpressionSyntax => "an assignment",
            _ when type != null && !IsInt(type) && !IsBool(type) => "a node of type " + type.ToDisplayString() + " (only int and bool nodes have a place in the fact)",
            _ => e.Kind() + " has no place in the fact",
        };
    }
}

using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Core.Rules;

internal static class Terms
{
    internal static readonly TypeRef Int = new("int");
    internal static readonly TypeRef Long = new("long");
    internal static readonly TypeRef Bool = new("bool");

    internal static Expr Num(int value) => new IntConst(value);

    internal static Expr Ref(LocalVar local) => new LocalRef(local);

    internal static Expr Plus(Expr left, Expr right) => new Binary(BinaryOp.Add, left, right);

    internal static Expr Sum(Expr left, Expr right) => new Binary(BinaryOp.Add, left, right, true);

    internal static Expr Minus(Expr left, Expr right) => new Binary(BinaryOp.Subtract, left, right);

    internal static Expr CheckedMinus(Expr left, Expr right) => new Binary(BinaryOp.Subtract, left, right, true);

    internal static Expr Less(Expr left, Expr right) => new Binary(BinaryOp.Less, left, right);

    internal static Expr Below(Expr left, Expr right) => new Binary(BinaryOp.UnsignedLess, left, right);

    internal static Expr AtLeast(Expr left, Expr right) => new Binary(BinaryOp.GreaterOrEqual, left, right);

    internal static Expr Over(Expr left, Expr right) => new Binary(BinaryOp.Greater, left, right);

    internal static Expr Same(Expr left, Expr right) => new Binary(BinaryOp.Equal, left, right);

    internal static Expr Differs(Expr left, Expr right) => new Binary(BinaryOp.NotEqual, left, right);

    internal static Expr Both(Expr left, Expr right) => new Binary(BinaryOp.And, left, right);

    internal static Expr Not(Expr operand) => new Unary(UnaryOp.Not, operand);

    internal static Expr Length(Expr list) => new ReadCount(list, SourceKind.List);

    internal static Expr At(Expr list, Expr index) => new ReadAt(list, index, SourceKind.List);

    internal static Expr Slot(Expr array, Expr index) => new ReadAt(array, index, SourceKind.Array);

    internal static Stmt Set(LocalVar target, Expr value) => new Assign(target, value);

    internal static Stmt Bump(LocalVar target, int by) =>
        new Assign(target, by < 0 ? Minus(Ref(target), Num(-by)) : Plus(Ref(target), Num(by)));

    internal static Stmt When(Expr condition, params Stmt[] then) => new If(condition, [.. then], []);

    internal static Stmt Give(Expr value) => new Return(value);

    internal static Stmt Missing(TypeRef item, bool orDefault, ThrowKind kind, string? parameter) =>
        orDefault ? Give(new DefaultOf(item)) : new Throw(kind, parameter);

    internal static ImmutableArray<Stmt> Block(params Stmt[] statements) => [.. statements];
}

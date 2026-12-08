// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>BitAnd, BitOr and BitXor are the operators `&`, `|` and `^` on ints, ShiftLeft and ShiftRight `<<` and `>>` by an int (the count is a literal 0 to 31 where the rules use them; the shift of a negative int keeps its sign); And and Or are the short circuit operators on bools. UnsignedLess is `(uint)left &lt; (uint)right`, the BCL's one-comparison range check of an index (`(uint)index &lt; (uint)length`).</summary>
public enum BinaryOp { Add, Subtract, Multiply, Divide, Less, LessOrEqual, Greater, GreaterOrEqual, Equal, NotEqual, And, Or, UnsignedLess, BitAnd, BitOr, BitXor, ShiftLeft, ShiftRight }

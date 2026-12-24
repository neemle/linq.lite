namespace LinqLite.Emit;

// What the static type of a Concat operand says: a class, struct or array is never a System.Linq iterator.
public enum OperandShape
{
    Open,
    Closed,
    Text,
}

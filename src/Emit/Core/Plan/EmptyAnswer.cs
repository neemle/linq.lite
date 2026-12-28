namespace LinqLite.Emit.Core;

// What System.Linq answers at the link call when the source is an empty array.
internal enum EmptyAnswer
{
    AnswersEmpty,
    ReturnsOperand,
    ReturnsSource,
    Runs,
}

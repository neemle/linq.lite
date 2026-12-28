namespace LinqLite.Generator;

// The types that tell the overloads of a reducing terminal apart.
internal enum ReductionType
{
    Other,
    Int,
    Number,
    Open,
    Condition,
    Order,
    Equality,
}

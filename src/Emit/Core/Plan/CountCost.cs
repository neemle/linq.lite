namespace LinqLite.Emit.Core;

// Walk: the number is known ahead, but System.Linq still runs a lambda for every element it counts.
internal enum CountCost
{
    Free,
    Walk,
    Unknown,
}

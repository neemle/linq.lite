using System;

namespace LinqLite.Emit;

[Flags]
public enum EmissionRequirement
{
    None = 0,
    PredicateArgument = 1,
    IntResult = 2,
    BoolResult = 4,
    IntLastElement = 8,
    LastElementResult = 16,
    NullableLastElementResult = 32,
    IndexArgument = 64,
    ValueArgument = 128,
    FormArguments = 256,
    ClosedOverWindow = 512,
    SteppedSelects = 1024,
}

using System;

namespace LinqLite.Emit;

[Flags]
internal enum TerminalTraits
{
    None = 0,
    Only = 1,
    IntSource = 2,
    Raises = 4,
    KeepsSmaller = 8,
}

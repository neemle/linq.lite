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
    Folds = 16,
    WrittenText = 32,
    SpanRaise = 64,
    OwnFrame = 128,
    Reduces = 256,
    NumberSource = 512,
    TestsNulls = 1024,
}

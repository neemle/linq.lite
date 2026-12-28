using System.Runtime.CompilerServices;

// Near the largest element an array takes, 64 KB: each copy of one shows in the stack.
[InlineArray(8000)]
struct Huge
{
    private long _first;
}

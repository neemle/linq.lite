using System.Collections.Immutable;
using System.Reflection.Emit;

namespace LinqLite.Integration;

public readonly record struct IlInstruction(int Offset, OpCode Code, int Operand, ImmutableArray<int> Targets);

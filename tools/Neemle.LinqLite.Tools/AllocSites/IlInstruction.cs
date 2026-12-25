using System.Collections.Immutable;
using System.Reflection.Emit;

namespace Neemle.LinqLite.Tools;

internal readonly record struct IlInstruction(int Offset, OpCode Code, int Operand, ImmutableArray<int> Targets);

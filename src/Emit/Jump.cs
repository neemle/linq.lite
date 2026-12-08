namespace Neemle.LinqLite.Emit;

public enum JumpKind { Continue, Break, Goto }

/// <summary>How an edge is written: the loop statement that fits when the target is the innermost loop, otherwise a goto to a label.</summary>
public sealed record Jump(JumpKind Kind, string? Label);

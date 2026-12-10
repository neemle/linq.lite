namespace Neemle.LinqLite.Emit;

public sealed record ChainStep(int Index, string Type, string? Check, string? Element = null, bool Direct = false);

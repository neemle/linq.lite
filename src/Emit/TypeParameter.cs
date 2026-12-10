namespace LinqLite.Emit;

public sealed record TypeParameter(string Name, EquatableArray<string> Constraints);

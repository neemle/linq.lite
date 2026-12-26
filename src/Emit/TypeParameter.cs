namespace LinqLite.Emit;

// A carried parameter stands for a type of the call site that the generated file cannot write (LINQ-382).
public sealed record TypeParameter(string Name, bool Carried = false);

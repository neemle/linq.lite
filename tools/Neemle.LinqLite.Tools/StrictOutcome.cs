namespace Neemle.LinqLite.Tools;

// Whether the generator took the chain of a shape and what it reported; Differs: how another runtime's build does.
internal sealed record StrictOutcome(string Shape, bool Taken, string Note, string? Differs = null);

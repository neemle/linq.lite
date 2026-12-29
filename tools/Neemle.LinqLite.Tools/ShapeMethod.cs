namespace Neemle.LinqLite.Tools;

// The method of tests/Strict that writes the chain of a shape, named like the shape, and the source it starts on.
internal sealed record ShapeMethod(string Name, string File, int Line, string? Source = null);

namespace Strict;

// One chain: its name is the name of the method that writes it. MinLength keeps a shape that would throw on a
// shorter source out of those lengths.
internal sealed record Shape(string Name, Func<Data, long> Run, int MinLength = 0);

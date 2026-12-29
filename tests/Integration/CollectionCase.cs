using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One root type of the collection differential: its static type, its declarations and what is done to an instance.
public sealed record CollectionCase(
    string Name,
    string Type,
    string Element,
    string Probe,
    string[] Makers,
    string[] Changes,
    string Declarations,
    CollectionRoot Sample,
    TerminalKind[]? Bare = null,
    SourceCall? Opening = null)
{
    public override string ToString() => Name;
}

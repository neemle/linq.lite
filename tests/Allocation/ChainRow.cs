// One row of ChainFirstCallPrograms: the chain, its element type, its root and the lengths of its operands.
namespace LinqLite.Integration.Tests;

internal sealed record ChainRow(
    string Name,
    string Element,
    string Root,
    int Length,
    int More,
    params string[] Links)
{
    public bool Generic => Root is "range" or "repeat";
}

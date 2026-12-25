using System.Collections.Immutable;

namespace Neemle.LinqLite.Tools;

internal sealed record CellSet(ImmutableArray<string> Terminals, ImmutableArray<CellShape> Shapes)
{
    public bool Contains(Cell cell) => Terminals.Contains(cell.Terminal) && Shapes.Contains(cell.Shape);
}

using System;

namespace Neemle.LinqLite.Tools;

// A chain with the method that writes it. The position comes from who wrote the program, never from a generated name.
internal sealed record ListedChain(ChainEntry Entry, Cell Cell, bool Accepted, string Label)
{
    private const string AcceptedWord = "accepted";

    private const string RefusedWord = "refused";

    private const int Columns = 7;

    public string Line => string.Join(
        '\t',
        Entry.Class,
        Entry.Method,
        Cell.Terminal,
        Cell.Shape.Root,
        Cell.Shape.Layout,
        Accepted ? AcceptedWord : RefusedWord,
        Label);

    public static ListedChain Parse(string line)
    {
        var words = line.Split('\t');
        return words.Length == Columns
            && Enum.TryParse<ChainLayout>(words[4], out var layout)
            && Enum.IsDefined(layout)
            && words[5] is AcceptedWord or RefusedWord
                ? new ListedChain(
                    new ChainEntry(words[0], words[1]),
                    new Cell(words[2], new CellShape(words[3], layout)),
                    words[5] == AcceptedWord,
                    words[6])
                : throw new ToolFailure($"the chain table holds a line that names no chain: {line.Safe()}");
    }
}

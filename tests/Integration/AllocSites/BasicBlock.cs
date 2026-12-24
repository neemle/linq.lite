namespace LinqLite.Integration;

public sealed record BasicBlock(int First, int Last)
{
    public List<int> Next { get; } = [];

    public List<int> Raised { get; } = [];

    public bool Ends { get; set; }
}

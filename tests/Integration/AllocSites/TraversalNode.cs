namespace LinqLite.Integration;

public sealed class TraversalNode(int method, bool root)
{
    public int Method { get; } = method;

    public bool Root { get; } = root;

    public CallEdge? Reached { get; set; }

    public TraversalNode? Parent { get; set; }

    public List<(TraversalNode Caller, int Instruction)> Incoming { get; } = [];

    public bool InLoop { get; set; }

    public bool ThrowOnly { get; set; } = !root;

    public bool Unconditional { get; set; } = root;

    public Guard Guard { get; set; } = Guard.Unconditional;
}

namespace LinqLite.Integration;

public sealed class MethodModel(string name, MethodScan scan, FlowGraph graph, GuardReader guards)
{
    private readonly Dictionary<int, BlockFlags> _flags = [];

    public string Name { get; } = name;

    public MethodScan Scan { get; } = scan;

    public BlockFlags At(int instruction)
    {
        var block = graph.BlockOf(instruction);
        if (!_flags.TryGetValue(block, out var flags))
        {
            flags = new BlockFlags(graph.InLoop(block), !graph.Returns(block), guards.Of(graph, block));
            _flags.Add(block, flags);
        }

        return flags;
    }
}

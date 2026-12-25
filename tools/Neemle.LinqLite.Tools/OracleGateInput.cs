using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record OracleGateInput(
    string Channel,
    string Directory,
    string Commit,
    string? Needs,
    string? WholeGen = null,
    string? WholeIds = null)
{
    // The one shard the gate reads; without it the gate reads every shard of the channel.
    public ShardSpec? Only { get; init; }

    public static OracleGateInput From(string[] args, ToolContext tool)
    {
        var commit = tool.Variable("GITHUB_SHA");
        if (string.IsNullOrWhiteSpace(commit))
        {
            throw new ToolFailure("GITHUB_SHA is not set");
        }

        var needs = tool.Variable("NEEDS");
        var (gen, ids) = (args.ElementAtOrDefault(2), args.ElementAtOrDefault(3));
        return new OracleGateInput(args[0], args[1], commit, needs, gen, ids);
    }
}

using Neemle.LinqLite.Tools;

namespace LinqLite.Oracle;

internal sealed record CliArguments(string? Path, ShardSpec? Shard, string? Ids, string? Chains)
{
    private const string ShardOption = "--shard";

    private const string IdsOption = "--ids";

    private const string ChainsOption = "--chains";

    private const string Usage = "usage: [<program file>] [--shard <index>/<count>] [--ids <file>] [--chains <file>]";

    public static CliArguments Parse(string[] args)
    {
        var rest = args.ToList();
        var shard = Take(rest, ShardOption);
        var ids = Take(rest, IdsOption);
        var chains = Take(rest, ChainsOption);
        if (rest.Count > 1 || rest.Any(argument => argument.StartsWith("--", StringComparison.Ordinal)))
        {
            throw new ToolFailure(Usage);
        }

        return new CliArguments(rest.FirstOrDefault(), shard is null ? null : ShardSpec.Parse(shard), ids, chains);
    }

    private static string? Take(List<string> rest, string option)
    {
        var at = rest.IndexOf(option);
        if (at < 0)
        {
            return null;
        }

        if (at == rest.Count - 1)
        {
            throw new ToolFailure(Usage);
        }

        var value = rest[at + 1];
        rest.RemoveRange(at, 2);
        return value;
    }
}

using Neemle.LinqLite.Tools;

namespace LinqLite.Oracle;

internal sealed record CliArguments(string? Path, ShardSpec? Shard)
{
    private const string ShardOption = "--shard";

    private const string Usage = "usage: [<program file>] [--shard <index>/<count>]";

    public static CliArguments Parse(string[] args)
    {
        var rest = args.ToList();
        var at = rest.IndexOf(ShardOption);
        var shard = at < 0 ? null : TakeShard(rest, at);
        if (rest.Count > 1 || rest.Any(argument => argument.StartsWith("--", StringComparison.Ordinal)))
        {
            throw new ToolFailure(Usage);
        }

        return new CliArguments(rest.FirstOrDefault(), shard);
    }

    private static ShardSpec TakeShard(List<string> rest, int at)
    {
        if (at == rest.Count - 1)
        {
            throw new ToolFailure(Usage);
        }

        var shard = ShardSpec.Parse(rest[at + 1]);
        rest.RemoveRange(at, 2);
        return shard;
    }
}

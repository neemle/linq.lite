namespace Neemle.LinqLite.Tools;

internal sealed record OracleGateInput(
    string Channel,
    string Directory,
    string Commit,
    string? Needs,
    string? WholeGen = null)
{
    public static OracleGateInput From(string[] args, ToolContext tool)
    {
        var commit = tool.Variable("GITHUB_SHA");
        if (string.IsNullOrWhiteSpace(commit))
        {
            throw new ToolFailure("GITHUB_SHA is not set");
        }

        return new OracleGateInput(args[0], args[1], commit, tool.Variable("NEEDS"), args.Length > 2 ? args[2] : null);
    }
}

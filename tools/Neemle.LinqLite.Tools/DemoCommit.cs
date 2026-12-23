namespace Neemle.LinqLite.Tools;

internal static class DemoCommit
{
    public static string Read(ToolContext tool)
    {
        var commit = tool.Variable("GITHUB_SHA");
        return string.IsNullOrWhiteSpace(commit) ? throw new ToolFailure("GITHUB_SHA is not set") : commit;
    }
}

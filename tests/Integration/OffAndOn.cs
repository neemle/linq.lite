using Xunit;

namespace LinqLite.Integration.Tests;

internal static class OffAndOn
{
    public static ConsumerResult Run(IReadOnlyDictionary<string, string> files, params string[] properties)
    {
        var off = ConsumerBuild.Run(files, [.. properties, "-p:LinqLiteEnabled=false"]);
        var on = ConsumerBuild.Run(files, properties);

        Assert.True(off.ExitCode == 0, off.BuildLog + off.Output);
        Assert.True(on.ExitCode == 0, on.BuildLog + on.Output);
        Assert.Contains("0 Warning(s)", on.BuildLog, StringComparison.Ordinal);
        Assert.Equal(off.Output, on.Output);
        Assert.Empty(off.GeneratedFiles);
        return on;
    }

    public static ConsumerResult Run(string program, params string[] properties) =>
        Run(new Dictionary<string, string> { ["Program.cs"] = program }, properties);

    public static int Lines(ConsumerResult result, string text) =>
        result.ErrorLog.Split('\n').Count(line => line.Contains(text, StringComparison.Ordinal));
}

using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StyleCommandTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void TheSolutionIsVerifiedByTheSdkFormatterAndItsExitCodeIsKept(int exit)
    {
        var calls = new List<string>();
        var command = new StyleCommand(call =>
        {
            calls.Add(call.File + " " + string.Join(' ', call.Arguments));
            return new ProcessResult(exit, "", "");
        });

        Assert.Equal(exit, command.Execute("/repo"));
        Assert.Equal(["dotnet format " + Path.Join("/repo", "LinqLite.slnx") + " --verify-no-changes"], calls);
    }
}

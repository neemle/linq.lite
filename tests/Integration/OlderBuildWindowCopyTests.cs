using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// Code built against System.Linq 10 may run on 11, which leaves an empty window uncopied: the running one is asked.
public sealed class OlderBuildWindowCopyTests
{
    [Theory]
    [InlineData("KA", 10, true)]
    [InlineData("KP", 10, true)]
    [InlineData("KC", 10, true)]
    [InlineData("KA", 11, false)]
    public void AnUnguardedCopyIsSkippedForNoElementOnANewerRuntime(string links, int major, bool asks)
    {
        foreach (var root in new[] { RootKind.Array, RootKind.List })
        {
            var built = EmitterPlans.Build(links, TerminalKind.ToArray);
            var plan = built with { Root = root, Terminal = built.Terminal with { LinqMajor = major } };

            var text = Emitter.Emit(plan).Render();

            Assert.Equal(asks, text.Contains(
                "count != 0 || size < lower && global::System.Environment.Version.Major < 11",
                StringComparison.Ordinal));
        }
    }
}

using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShapeKeyWhitespaceTests
{
    [Fact]
    public void EquivalentTypeTextHasTheSameKeyWhenRenderedDocumentsAreEqual()
    {
        var original = EmitterPlans.Build("W", TerminalKind.Count);
        var spaced = original with
        {
            Stages =
            [
                original.Stages[0] with
                {
                    ArgumentType = original.Stages[0].ArgumentType + " ",
                },
            ],
        };

        Assert.True(Emitter.Check(original).Accepted);
        Assert.True(Emitter.Check(spaced).Accepted);

        const string scope = "Ssame";
        Assert.Equal(
            Emitter.Emit([original], scope).Render(),
            Emitter.Emit([spaced], scope).Render());
        Assert.Equal(Emitter.ShareKey(original), Emitter.ShareKey(spaced));
    }
}

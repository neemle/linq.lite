using LinqLite.Emit;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Xunit;

namespace LinqLite.Integration.Tests;

// The deepest accepted type is half of what a rendered model holds: a Composer that holds more or less fails here.
public sealed class DeepTypeLimitTests
{
    // The namespace, the class, the method and the parameter, with the type inside the last list, stand beside them.
    private const int Around = 5;

    [Fact]
    public void TheComposerRendersTwiceTheDeepestTypeThatIsAcceptedAndNoMore()
    {
        var most = (2 * TypeText.Deepest) - Around;

        Taking(most).Render();
        var refused = Assert.ThrowsAny<Exception>(() => Taking(most + 1).Render());

        Assert.Contains("GEN001", refused.Message, StringComparison.Ordinal);
    }

    private static CsDocument Taking(int lists)
    {
        var type = Enumerable.Range(0, lists).Aggregate((CsType)Cs.Int, (inner, _) => Cs.Generic("List", inner));
        var method = new CsMethod(Cs.Type("void"), "Take")
        {
            Parameters = new Values<CsParameter>([new CsParameter(type, "value")]),
            Body = Cs.Body(),
        };
        var holder = new CsTypeDeclaration(Neemle.CSharpComposer.Model.TypeKind.Class, "Holder")
        {
            Members = new Values<CsMember>([method]),
        };
        var space = new CsNamespace("Generated", new Values<CsNode>([holder]));
        return new CsDocument(CsLanguageVersion.CSharp14) { Items = new Values<CsNode>([space]) };
    }
}

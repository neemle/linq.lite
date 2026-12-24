using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The missing element comes from a method of its own: `default` of a struct is a hidden local of its frame.
internal static class Nothing
{
    private const string ClassName = "Nothing";

    private const string Of = "Of";

    private const string Element = "T";

    public static CsStatement Answered(Terminal terminal) =>
        Cs.Return(NodeFactory.Generic(ClassName, Of, TypeText.Parse(terminal.ResultType)).Call());

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (TerminalForms.Result(shape.Plan.Terminal.Kind) != ResultForm.ElementOrDefault)
        {
            yield break;
        }

        yield return Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static()
            .Method(Cs.TypeParameter(Element), Of).Public().Static().Generic(Element)
            .Attribute(SiteBuilder.Inlined())
            .Body(Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default()))).End()
            .End().Build().Types[0];
    }
}

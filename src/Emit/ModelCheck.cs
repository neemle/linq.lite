using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The names of a model before it is rendered; what would need binding to decide is accepted.
public static class ModelCheck
{
    public static string? Fault(CsDocument document)
    {
        var walk = new ModelWalk(ModelTypes.Of(document), document.LanguageVersion >= CsLanguageVersion.CSharp8);
        walk.Visit(document, ModelScope.Root());
        return walk.Fault;
    }
}

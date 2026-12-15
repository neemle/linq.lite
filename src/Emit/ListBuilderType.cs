using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ListBuilderType
{
    public static bool Uses(ChainShape shape) =>
        shape.Plan.Terminal.Kind == TerminalKind.ToList
        && shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.Where);

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (!Uses(shape))
        {
            yield break;
        }

        var container = Cs.Document(Emitter.Version).Class(ListBuilderNames.Container).Modifier("file").Static();
        container = InlineStruct(container, ListBuilderNames.Scratch, 8, ListBuilderNames.Item);
        container = InlineStruct(container, ListBuilderNames.Segments, 27, Cs.Array(ListBuilderNames.Item, 1));
        yield return Builder(container).End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> InlineStruct(
        TypeBuilder<FileBuilder> container,
        string name,
        int length,
        CsType element) =>
        container.Struct(name).Public().Generic(ListBuilderNames.Element)
            .Attribute(ListBuilderNames.InlineArray(length))
            .Field(element, "_element").Private().End()
            .End();

    private static TypeBuilder<FileBuilder> Builder(TypeBuilder<FileBuilder> container)
    {
        var item = ListBuilderNames.Item;
        var span = ListBuilderNames.SpanOf(item);
        var type = container.Struct(ListBuilderNames.Builder).Public().Ref()
            .Generic(ListBuilderNames.Element)
            .Field(span, ListBuilderNames.First).Private().End()
            .Field(span, ListBuilderNames.Current).Private().End()
            .Field(Cs.Generic(ListBuilderNames.Segments, item), ListBuilderNames.Held).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Used).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Full).Private().End()
            .Field(Cs.Type("int"), ListBuilderNames.Count).Private().End();
        type = ListBuilderMembers.Create(type, item, span);
        type = ListBuilderMembers.Add(type, item);
        type = ListBuilderMembers.Grow(type, item);
        type = ListBuilderMembers.ToList(type, item);
        return ListBuilderMembers.Dispose(type, item).End();
    }
}

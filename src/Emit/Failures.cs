using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class Failures
{
    private const string ClassName = "Failures";

    private const string Exception = "InvalidOperationException";

    private const string Read = "Read";

    public static CsStatement Missing(ChainShape shape) => Thrown(MissingName(shape));

    public static CsStatement Second(ChainShape shape) => Thrown(SecondName(shape));

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        var missing = TerminalForms.Raises(kind);
        var second = TerminalForms.Only(kind);
        if (!missing && !second)
        {
            yield break;
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        if (missing)
        {
            type = Factory(type, shape, MissingName(shape), Empty());
        }

        if (second)
        {
            type = Factory(type, shape, SecondName(shape), Two());
        }

        yield return type.End().Build().Types[0];
    }

    internal static CsStatement Thrown(string factory) =>
        Cs.Throw(Cs.Id(ClassName).Member(factory).Call());

    internal static bool IsIndexed(TerminalKind kind) => TerminalForms.Argument(kind) == TerminalArgumentForm.Index;

    private static string MissingName(ChainShape shape) =>
        TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind) ? "NoMatch" : "NoElements";

    private static string SecondName(ChainShape shape) =>
        TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind) ? "MoreThanOneMatch" : "MoreThanOneElement";

    private static TypeBuilder<FileBuilder> Factory(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name,
        CsExpression source)
    {
        var field = "s_" + name;
        var kept = Cs.Id(field);
        var message = Cs.Binary(CsOperator.Coalesce, kept, Cs.Assign(kept, Cs.Id(Read + name).Call()));
        return type
            .Field(Cs.Nullable(Cs.Type("string")), field).Private().Static().End()
            .Method(Cs.Type(Exception), name).Public().Static()
            .Body(Cs.Return(NodeFactory.New(Cs.Type(Exception), message))).End()
            .Method(Cs.Type("string"), Read + name).Private().Static()
            .Body(Reading(shape, source)).End();
    }

    private static CsStatement Reading(ChainShape shape, CsExpression source)
    {
        var kind = shape.Plan.Terminal.Kind;
        if (TerminalForms.Result(kind) == ResultForm.Int)
        {
            return Keeping(shape, source);
        }

        var method = NodeFactory.Generic("global::System.Linq.Enumerable", TerminalForms.Method(kind), Cs.Type("int"));
        var always = Cs.Lambda(Cs.Literal(true), Cs.LambdaParameter("_", null, null)) with { IsStatic = true };
        CsExpression[] arguments = TerminalForms.TakesPredicate(kind) ? [source, always] : [source];
        var text = method.Call(arguments).Member("ToString").Call();
        var raised = Cs.Id("raised").Member("Message");
        return Cs.Try(
            Cs.Body(Cs.Return(text)),
            new Values<CsCatch>([Cs.Catch(Cs.Type(Exception), Cs.Body(Cs.Return(raised)), "raised")]),
            null);
    }

    private static CsStatement Keeping(ChainShape shape, CsExpression source)
    {
        var kind = shape.Plan.Terminal.Kind;
        var text = NodeFactory.TypeReference(Cs.Type("global::System.Linq.Enumerable"))
            .Member(TerminalForms.Method(kind)).Call(source).Member("ToString").Call();
        var kept = Cs.Id("s_" + MissingName(shape));
        var stored = Cs.Assign(kept, Cs.Id("raised").Member("Message"));
        var unmatched = Cs.Binary(CsOperator.Equal, stored, Cs.Literal(null));
        var handler = Cs.Catch(Cs.Type(Exception), Cs.Body(Cs.Return(Cs.Literal(string.Empty))), "raised");
        return Cs.Try(
            Cs.Body(Cs.Return(text)),
            new Values<CsCatch>([handler with { Filter = unmatched }]),
            null);
    }

    private static CsExpression Empty() =>
        NodeFactory.Generic("global::System.Array", "Empty", Cs.Type("int")).Call();

    private static CsExpression Two() =>
        NodeFactory.Generic("global::System.GC", "AllocateArray", Cs.Type("int")).Call(Cs.Literal(2));
}

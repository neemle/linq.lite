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

    private const string Switch = "System.Resources.UseSystemResourceKeys";

    private const string OverEmptyArray = "OverEmptyArray";

    private const string SpanText = "SpanText";

    private const string Message = "message";

    private const string Named = "named";

    private static readonly Dictionary<string, string> Texts = new()
    {
        ["NoElements"] = "Sequence contains no elements",
    };

    private static readonly Dictionary<string, (string Key, string Text)> SpanTexts = new()
    {
        ["NoElements"] = ("InvalidOperation_NoElements", "Sequence contains no elements."),
    };

    public static CsStatement Missing(ChainShape shape) => Thrown(MissingName(shape));

    public static CsStatement Second(ChainShape shape) => Thrown(SecondName(shape));

    public static CsStatement MissingOverEmptyArray(ChainShape shape) => Thrown(MissingName(shape) + OverEmptyArray);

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
            type = Factory(type, MissingName(shape), Reading(shape, Empty()));
        }

        if (missing && RaisesOverEmptyArray(shape))
        {
            type = EmptyArrayFactory(type, MissingName(shape));
        }

        if (second)
        {
            type = Factory(type, SecondName(shape), Reading(shape, Two()));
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

    private static bool RaisesOverEmptyArray(ChainShape shape) =>
        EmptyArray.Applies(shape) && TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Int;

    private static TypeBuilder<FileBuilder> Factory(
        TypeBuilder<FileBuilder> type,
        string name,
        IEnumerable<CsStatement> reading)
    {
        var field = "s_" + name;
        var kept = Cs.Id(field);
        var message = Cs.Binary(CsOperator.Coalesce, kept, Cs.Assign(kept, Cs.Id(Read + name).Call()));
        return type
            .Field(Cs.Nullable(Cs.Type("string")), field).Private().Static().End()
            .Method(Cs.Type(Exception), name).Public().Static()
            .Body(Cs.Return(NodeFactory.New(Cs.Type(Exception), message))).End()
            .Method(Cs.Type("string"), Read + name).Private().Static()
            .Body([.. reading]).End();
    }

    private static TypeBuilder<FileBuilder> EmptyArrayFactory(TypeBuilder<FileBuilder> type, string name)
    {
        var condition = Cs.Attribute(
            Cs.Type("global::System.Diagnostics.Conditional"),
            Cs.Arg(Cs.Literal("NET11_0_OR_GREATER")));
        var (key, text) = SpanTexts[name];
        var span = NodeFactory.Conditional(Cs.Id(Named), Cs.Literal(key), Cs.Literal(text));
        return Factory(type, name + OverEmptyArray, Chosen(name))
            .Method(Cs.Type("void"), SpanText).Private().Static().Attribute(condition)
            .Parameter(Cs.Type("bool"), Named)
            .Parameter(Cs.Type("string"), Message, "ref")
            .Body(Cs.Statement(Cs.Assign(Cs.Id(Message), span))).End();
    }

    private static IEnumerable<CsStatement> Chosen(string name)
    {
        var named = Cs.Id(Named);
        var message = Cs.Id(Message);
        yield return Cs.Local(Cs.Type("bool"), "keys", Cs.Literal(false));
        yield return Cs.Local(Cs.Type("bool"), Named, ResourceKeys());
        yield return Cs.Local(Cs.Type("string"), Message, Written(name, named));
        yield return Cs.Statement(Cs.Id(SpanText).Call(named, NodeFactory.Ref(message)));
        yield return Cs.Return(message);
    }

    private static IEnumerable<CsStatement> Reading(ChainShape shape, CsExpression source)
    {
        var kind = shape.Plan.Terminal.Kind;
        if (TerminalForms.Result(kind) == ResultForm.Int)
        {
            return
            [
                Cs.Local(Cs.Type("bool"), "keys", Cs.Literal(false)),
                Cs.Return(Written(MissingName(shape), ResourceKeys())),
            ];
        }

        var method = NodeFactory.Generic("global::System.Linq.Enumerable", TerminalForms.Method(kind), Cs.Type("int"));
        var always = Cs.Lambda(Cs.Literal(true), Cs.LambdaParameter("_", null, null)) with { IsStatic = true };
        CsExpression[] arguments = TerminalForms.TakesPredicate(kind) ? [source, always] : [source];
        var text = method.Call(arguments).Member("ToString").Call();
        var raised = Cs.Id("raised").Member("Message");
        return
        [
            Cs.Try(
                Cs.Body(Cs.Return(text)),
                new Values<CsCatch>([Cs.Catch(Cs.Type(Exception), Cs.Body(Cs.Return(raised)), "raised")]),
                null),
        ];
    }

    private static CsExpression ResourceKeys()
    {
        var keys = Cs.Id("keys");
        var asked = NodeFactory.TypeReference(Cs.Type("global::System.AppContext"))
            .Member("TryGetSwitch").Call(Cs.Literal(Switch), NodeFactory.Out(keys));
        return Cs.Binary(CsOperator.AndAlso, asked, keys);
    }

    private static CsExpression Written(string name, CsExpression named) =>
        NodeFactory.Conditional(named, Cs.Literal(name), Cs.Literal(Texts[name]));

    private static CsExpression Empty() =>
        NodeFactory.Generic("global::System.Array", "Empty", Cs.Type("int")).Call();

    private static CsExpression Two() =>
        NodeFactory.Generic("global::System.GC", "AllocateArray", Cs.Type("int")).Call(Cs.Literal(2));
}

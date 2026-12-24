using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Rendering;

namespace LinqLite.Emit;

internal static class NodeFactory
{
    public static CsExpression New(CsType type, params CsExpression[] arguments) =>
        new(ExpressionKind.New, string.Empty, new Values<CsExpression>(arguments)) { Type = type };

    public static CsExpression NewArray(CsType element, CsExpression length) =>
        new(ExpressionKind.Array, string.Empty, new Values<CsExpression>([length]))
        {
            Type = Created(element),
            ArrayRank = 1,
        };

    public static CsExpression Ref(CsExpression value) =>
        new(ExpressionKind.Argument, string.Empty, new Values<CsExpression>([value]))
        {
            ArgumentModifier = ArgumentModifier.Ref,
        };

    public static CsExpression Out(CsExpression value) =>
        new(ExpressionKind.Argument, string.Empty, new Values<CsExpression>([value]))
        {
            ArgumentModifier = ArgumentModifier.Out,
        };

    public static CsExpression Declaration(CsType type, string name) =>
        new(ExpressionKind.Declaration, name, new Values<CsExpression>([])) { Type = type };

    public static CsExpression RefValue(CsExpression value) =>
        new(ExpressionKind.Ref, string.Empty, new Values<CsExpression>([value]));

    public static CsExpression Conditional(CsExpression test, CsExpression whenTrue, CsExpression whenFalse) =>
        new(ExpressionKind.Conditional, string.Empty, new Values<CsExpression>([test, whenTrue, whenFalse]));

    public static CsExpression This() =>
        new(ExpressionKind.This, string.Empty, new Values<CsExpression>([]));

    public static CsExpression Cast(CsType type, CsExpression value) =>
        new(ExpressionKind.Cast, string.Empty, new Values<CsExpression>([value])) { Type = type };

    public static CsExpression As(CsType type, CsExpression value) =>
        new(ExpressionKind.As, string.Empty, new Values<CsExpression>([value])) { Type = type };

    public static CsExpression Is(CsExpression value, CsPattern pattern) =>
        new(ExpressionKind.Is, string.Empty, new Values<CsExpression>([value])) { Pattern = pattern };

    public static bool IsName(CsNode node, string name) =>
        node is CsExpression { Kind: ExpressionKind.Identifier } expression && expression.Text == name;

    public static CsExpression TypeOf(CsType type) =>
        new(ExpressionKind.TypeOf, string.Empty, new Values<CsExpression>([])) { Type = type };

    public static CsStatement Int(string name, CsExpression value) => Cs.Local(Cs.Type("int"), name, value);

    public static CsForInitializer Counter(string name, CsExpression start) =>
        Cs.ForDeclaration(Cs.Type("int"), Cs.Variable(name, start));

    public static CsType Enumerator(CsType walked) =>
        new("Enumerator") { Form = TypeForm.Nested, Element = walked };

    public static CsExpression Default() =>
        new(ExpressionKind.Default, string.Empty, new Values<CsExpression>([]));

    public static CsExpression Checked(CsExpression value) =>
        new(ExpressionKind.Checked, string.Empty, new Values<CsExpression>([value]));

    public static CsExpression Unchecked(CsExpression value) =>
        new(ExpressionKind.Unchecked, string.Empty, new Values<CsExpression>([value]));

    public static CsExpression Unsigned(CsExpression value) => Unchecked(Cast(Cs.Type("uint"), value));

    public static CsExpression NullForgiving(CsExpression value) =>
        new(ExpressionKind.NullForgiving, string.Empty, new Values<CsExpression>([value]));

    public static CsExpression? Forgiven(CsExpression value) =>
        value.Kind == ExpressionKind.NullForgiving ? value.Arguments[0] : null;

    public static bool IsName(CsExpression value) => value.Kind == ExpressionKind.Identifier;

    public static CsExpression Index(CsExpression target, CsExpression index) =>
        new(ExpressionKind.Index, string.Empty, new Values<CsExpression>([target, index]));

    public static CsExpression TypeReference(CsType type) =>
        new(ExpressionKind.TypeReference, string.Empty, new Values<CsExpression>([])) { Type = type };

    public static CsExpression DynamicCode() =>
        TypeReference(Cs.Type("global::System.Runtime.CompilerServices.RuntimeFeature"))
            .Member("IsDynamicCodeSupported");

    public static CsExpression Generic(string type, string method, CsType argument) =>
        TypeReference(Cs.Type(type)).Member(method) with { TypeArguments = new Values<CsType>([argument]) };

    public static CsExpression GenericName(string name, IEnumerable<CsType> arguments) =>
        Cs.Id(name) with { TypeArguments = new Values<CsType>(arguments.ToArray()) };

    public static CsMethod ExplicitInterfaceMethod(CsType returnType, string name, CsType implemented,
        params CsStatement[] body) =>
        new(returnType, name) { ExplicitInterface = implemented, Body = Cs.Body(body) };

    public static CsDocument Document(CsLanguageVersion version, string header, params CsNamespace[] namespaces) =>
        new(version)
        {
            Header = header,
            NullableContext = NullableMode.Enable,
            Items = new Values<CsNode>([.. namespaces]),
        };

    public static CsNamespace Namespace(string name, params CsTypeDeclaration[] types) =>
        new(name, new Values<CsNode>([.. types]));

    public static CsNamespace Namespace(string name, IEnumerable<string> imports, params CsTypeDeclaration[] types) =>
        new(name, new Values<CsNode>(
            [.. imports.Select(import => (CsNode)new CsUsing("global::" + import)), .. types]));

    // `new T[]?[n]` does not parse: the element's rank annotations stay on the declared type, not the `new`.
    private static CsType Created(CsType type)
    {
        var ranks = new List<int>();
        while (Unannotated(type) is { Form: TypeForm.Array } array)
        {
            var group = new Stack<int>();
            for (type = array; type is { Form: TypeForm.Array, Element: { } inner }; type = inner)
            {
                group.Push(type.Rank);
            }

            ranks.AddRange(group);
        }

        return ranks.Aggregate(Named(type), Cs.Array);
    }

    internal static CsType Unannotated(CsType type) =>
        type is { Form: TypeForm.Nullable, Element: { Form: TypeForm.Array } array } ? array : type;

    internal static CsType Named(CsType type) => type switch
    {
        { Form: TypeForm.Tuple } => ValueTuple([.. type.Elements.Select(element => element.Type)]),
        { Form: TypeForm.Nullable, Element: { Form: TypeForm.Tuple } tuple } => Cs.Nullable(Named(tuple)),
        _ => type,
    };

    private static CsType ValueTuple(CsType[] elements) => Cs.Generic(
        "global::System.ValueTuple",
        elements.Length <= 7 ? elements : [.. elements[..7], ValueTuple(elements[7..])]);
}

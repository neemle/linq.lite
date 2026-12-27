using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class Failures
{
    private const string ClassName = "Failures";

    private const string Exception = "InvalidOperationException";

    private const string OutOfRange = "ArgumentOutOfRangeException";

    private const string IndexParameter = "index";

    private const string OutsideTheArray =
        "Index was out of range. Must be non-negative and less than the size of the collection.";

    private const string Read = "Read";

    private const string NullName = "IsNull";

    private const string Switch = "System.Resources.UseSystemResourceKeys";

    private const string OverEmptyArray = "OverEmptyArray";

    private const string OutsideEmptied = "OutsideEmptied";

    private const string Description = "description";

    private const string Major = "major";

    private const string At = "at";

    private static readonly Dictionary<string, string> Texts = new()
    {
        ["NoElements"] = "Sequence contains no elements",
        ["NoMatch"] = "Sequence contains no matching element",
        ["MoreThanOneElement"] = "Sequence contains more than one element",
        ["MoreThanOneMatch"] = "Sequence contains more than one matching element",
    };

    private static readonly Dictionary<string, (int Major, string Key, string Text)> SpanTexts = new()
    {
        ["NoElements"] = (11, "InvalidOperation_NoElements", "Sequence contains no elements."),
    };

    public static CsStatement Missing(ChainShape shape) => Thrown(MissingName(shape));

    public static CsStatement Second(ChainShape shape) => Thrown(SecondName(shape));

    public static CsStatement Outside() => Ranged(Cs.Literal(IndexParameter));

    public static CsStatement OverAnEmptyArray(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        if (IsIndexed(kind))
        {
            return EmptyArray.StaysIterator(shape)
                ? Thrown(OutsideEmptied)
                : Ranged(Cs.Literal(IndexParameter), Cs.Literal(OutsideTheArray));
        }

        return TerminalForms.SpanRaise(kind) ? Thrown(MissingName(shape) + OverEmptyArray) : Missing(shape);
    }

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        var missing = TerminalForms.Raises(kind);
        var second = TerminalForms.Only(kind);
        var emptied = DeclaresOutsideEmptied(shape);
        if (!missing && !second && !emptied)
        {
            yield break;
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        if (emptied)
        {
            type = EmptiedIndexFactory(type);
        }

        if (missing)
        {
            type = Factory(type, shape, MissingName(shape));
        }

        if (missing && RaisesOverEmptyArray(shape))
        {
            type = EmptyArrayFactory(type, shape, MissingName(shape));
        }

        if (second)
        {
            type = Factory(type, shape, SecondName(shape));
        }

        if (TerminalForms.TestsNulls(kind))
        {
            type = Absent(type, shape.Plan.Optimized);
        }

        yield return type.End().Build().Types[0];
    }

    public static CsExpression IsNull(CsType type, CsExpression value) =>
        NodeFactory.Generic(ClassName, NullName, type).Call(value);

    private static TypeBuilder<FileBuilder> Absent(TypeBuilder<FileBuilder> type, bool optimized) =>
        type.Method(Cs.Type("bool"), NullName).Public().Static().Generic("TValue")
            .Attribute(SiteBuilder.Impl("AggressiveInlining", "AggressiveOptimization"))
            .Parameter(Cs.TypeParameter("TValue"), "value")
            .Body(Cs.Return(NullTest.Of(optimized, Cs.TypeParameter("TValue"), Cs.Id("value")))).End();

    internal static CsStatement Thrown(string factory) =>
        Cs.Throw(Cs.Id(ClassName).Member(factory).Call());

    internal static bool Throws(TerminalKind kind) =>
        TerminalForms.Raises(kind) || TerminalForms.Only(kind) || kind == TerminalKind.ElementAt;

    internal static bool IsIndexed(TerminalKind kind) => TerminalForms.Argument(kind) == TerminalArgumentForm.Index;

    private static string MissingName(ChainShape shape) =>
        TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind) ? "NoMatch" : "NoElements";

    private static string SecondName(ChainShape shape) =>
        TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind) ? "MoreThanOneMatch" : "MoreThanOneElement";

    // Any Where or Select, because a form with an operand or a link taken out still reads this declaration.
    private static bool DeclaresOutsideEmptied(ChainShape shape) =>
        shape.Plan.Terminal.Kind == TerminalKind.ElementAt && shape.Plan.Stages.Any(EmptyArray.MakesIterator);

    private static bool RaisesOverEmptyArray(ChainShape shape) => TerminalForms.SpanRaise(shape.Plan.Terminal.Kind)
        && (EmptyArray.Applies(shape) || EmptyArray.AnswersOverNoOperands(shape));

    private static CsStatement Ranged(params CsExpression[] arguments) =>
        Cs.Throw(NodeFactory.New(Cs.Type(OutOfRange), arguments));

    private static TypeBuilder<FileBuilder> Factory(TypeBuilder<FileBuilder> type, ChainShape shape, string name) =>
        TerminalForms.WrittenText(shape.Plan.Terminal.Kind)
            ? Kept(type, name, Chosen(name))
            : type.Method(Cs.Type(Exception), name).Public().Static()
                .Body(Cs.Return(NodeFactory.New(Cs.Type(Exception), Cs.Literal(Texts[name])))).End();

    private static TypeBuilder<FileBuilder> Kept(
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

    private static TypeBuilder<FileBuilder> EmptyArrayFactory(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name) => Kept(type, name + OverEmptyArray, ChosenOverAnEmptyArray(name, shape));

    private static TypeBuilder<FileBuilder> EmptiedIndexFactory(TypeBuilder<FileBuilder> type)
    {
        var parameter = Cs.Literal(IndexParameter);
        var ofTheIterator = NodeFactory.New(Cs.Type(OutOfRange), parameter);
        var ofTheArray = NodeFactory.New(Cs.Type(OutOfRange), parameter, Cs.Literal(OutsideTheArray));
        return type.Method(Cs.Type(OutOfRange), OutsideEmptied).Public().Static()
            .Body(Cs.If(StandDown.Read(), Cs.Body(Cs.Return(ofTheIterator))), Cs.Return(ofTheArray)).End();
    }

    private static IEnumerable<CsStatement> Chosen(string name) =>
    [
        Cs.Local(Cs.Type("bool"), "keys", Cs.Literal(false)),
        Cs.Return(Written(name, ResourceKeys())),
    ];

    private static IEnumerable<CsStatement> ChosenOverAnEmptyArray(string name, ChainShape shape)
    {
        var (first, key, text) = SpanTexts[name];
        yield return Cs.Local(Cs.Type("bool"), "keys", Cs.Literal(false));
        if (EmptyArray.StaysIterator(shape))
        {
            yield return Cs.If(StandDown.Read(), Cs.Body(Cs.Return(Written(name, ResourceKeys()))));
        }

        foreach (var statement in MajorOfTheRuntime())
        {
            yield return statement;
        }

        // A build for an older framework can run on a newer one, so the key goes by the runtime as the text does.
        var reached = Cs.Binary(CsOperator.GreaterThanOrEqual, Cs.Id(Major), Cs.Literal(first));
        var named = NodeFactory.Conditional(reached, Cs.Literal(key), Cs.Literal(name));
        yield return Cs.If(ResourceKeys(), Cs.Body(Cs.Return(named)));
        yield return Cs.Return(NodeFactory.Conditional(reached, Cs.Literal(text), Cs.Literal(Texts[name])));
    }

    private static IEnumerable<CsStatement> MajorOfTheRuntime()
    {
        var description = Cs.Id(Description);
        var major = Cs.Id(Major);
        var at = Cs.Id(At);
        var runtime = Cs.Type("global::System.Runtime.InteropServices.RuntimeInformation");
        yield return Cs.Local(
            Cs.Type("string"), Description, NodeFactory.TypeReference(runtime).Member("FrameworkDescription"));
        yield return Cs.Local(Cs.Type("int"), Major, Cs.Literal(0));
        var space = description.Member("IndexOf").Call(Cs.Literal(' '));
        var start = Arithmetic.Sum(space, Cs.Literal(1));
        var step = new Values<CsExpression>([Arithmetic.Next(at)]);
        var shifted = Arithmetic.Product(major, Cs.Literal(10));
        var digit = Arithmetic.Difference(NodeFactory.Index(description, at), Cs.Literal('0'));
        var next = Cs.Body(Cs.Statement(Cs.Assign(major, Arithmetic.Sum(shifted, digit))));
        yield return Cs.For(Cs.ForVar(At, start), OnADigit(description, at), step, next);
    }

    private static CsExpression OnADigit(CsExpression description, CsExpression at)
    {
        var letter = NodeFactory.Index(description, at);
        var found = Cs.Binary(CsOperator.GreaterThan, at, Cs.Literal(0));
        var inside = Cs.Binary(CsOperator.LessThan, at, description.Member("Length"));
        var above = Cs.Binary(CsOperator.GreaterThanOrEqual, letter, Cs.Literal('0'));
        var below = Cs.Binary(CsOperator.LessThanOrEqual, letter, Cs.Literal('9'));
        return Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.AndAlso, found, inside),
            Cs.Binary(CsOperator.AndAlso, above, below));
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
}

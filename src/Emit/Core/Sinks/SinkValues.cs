using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What a sink knows of the value it reads: its type, the number inside a nullable one and whether it can be null.
internal static class SinkValues
{
    private const string Nulls = "Nulls";

    private const string IsNullName = "IsNull";

    private const string Value = "value";

    private const string Parameter = "TValue";

    // The element itself, or what the selector of the terminal makes of it.
    public static CsType Read(SinkNode node, ILoopDriver driver) => TerminalForms.Argument(node.Kind) switch
    {
        TerminalArgumentForm.Selector or TerminalArgumentForm.Projection or TerminalArgumentForm.Key
            or TerminalArgumentForm.KeyOrdered => TypeText.Parse(Reductions.Accumulated(
                new Terminal(node.Kind, node.ResultType, node.Location, node.Arguments))),
        _ => driver.Element,
    };

    public static (CsType Core, bool Nullable) Number(CsType type) => type switch
    {
        { Form: TypeForm.Nullable, Element: { } inner } => (inner, true),
        { Form: TypeForm.Generic, Element.Name: "global::System.Nullable" } => (type.Arguments[0], true),
        _ => (type, false),
    };

    public static bool NeverNull(CsType type) => type.Form == TypeForm.Tuple
        || (type.Form == TypeForm.Named && ValueTypes.Known(type.Name) == true);

    // A type whose kind only the runtime knows is tested by a helper, which never boxes a struct.
    public static CsExpression IsNull(CsType type, CsExpression value) =>
        type.Form is TypeForm.Array or TypeForm.Nullable
        || (type.Form == TypeForm.Named && ValueTypes.Known(type.Name) == false)
            ? Cs.Binary(CsOperator.Equal, value, Cs.Literal(null))
            : NodeFactory.Generic(Nulls, IsNullName, type).Call(value);

    public static IEnumerable<CsTypeDeclaration> Helpers()
    {
        var type = Cs.TypeParameter(Parameter);
        return
        [
            Cs.Document(Emitter.Version).Class(Nulls).Modifier("file").Static()
                .Method(Cs.Type("bool"), IsNullName).Public().Static().Generic(Parameter)
                .Attribute(SiteBuilder.Inlined())
                .Parameter(type, Value)
                .Body(Cs.Return(NullTest.Of(false, type, Cs.Id(Value)))).End()
                .End().Build().Types[0],
        ];
    }
}

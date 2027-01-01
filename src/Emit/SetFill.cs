using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A quiet second sequence of Except or Intersect into flags or a kept set: an array or a list allocates nothing.
internal static class SetFill
{
    public const string Keys = "Keys";
    public const string Flags = "Flags";

    private const string ClassName = "SetFill";
    private const string Set = "set";
    private const string Seen = "seen";
    private const string Operand = "operand";
    private const string Array = "array";
    private const string Listed = "listed";
    private const string Items = "global::System.Collections.Generic.IEnumerable";

    private static readonly CsType Element = Cs.TypeParameter("T");

    public static CsStatement Filled(string method, CsExpression set, CsExpression operand) =>
        Cs.Statement(Cs.Id(ClassName).Member(method).Call(set, operand));

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (!shape.Plan.Stages.Any(stage => stage.Quiet && stage.Operator is OperatorKind.Except
            or OperatorKind.ExceptBy or OperatorKind.Intersect or OperatorKind.IntersectBy))
        {
            return [];
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        return [Flagged(Keyed(type)).End().Build().Types[0]];
    }

    // The calls the reference's constructor makes: the count of a collection, then one enumeration.
    private static TypeBuilder<FileBuilder> Keyed(TypeBuilder<FileBuilder> type)
    {
        var set = Cs.Id(Set);
        var operand = Cs.Id(Operand);
        var collection = Cs.Generic("global::System.Collections.Generic.ICollection", Element);
        var counted = Cs.Id("counted");
        var count = NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member("Max")
            .Call(counted.Member("Count"), Cs.Literal(0));
        CsStatement[] Added(string source, string length) =>
        [
            Cs.Statement(set.Member("EnsureCapacity").Call(Cs.Id(source).Member(length))),
            Cs.ForEach(Element, "item", Cs.Id(source), Cs.Body(Cs.Statement(set.Member("Add").Call(Cs.Id("item"))))),
            Cs.Return(),
        ];
        return type.Method(Cs.Type("void"), Keys).Internal().Static().Generic("T")
            .Parameter(Cs.Generic("global::System.Collections.Generic.HashSet", Element), Set)
            .Parameter(Cs.Generic(Items, Element), Operand)
            .Body(
            [
                OfArray(Added(Array, "Length")),
                OfList(Added(Listed, "Count")),
                Cs.If(
                    NodeFactory.Is(operand, Cs.DeclarationPattern(collection, "counted")),
                    Cs.Body(Cs.Statement(set.Member("EnsureCapacity").Call(count)))),
                Cs.Statement(set.Member("UnionWith").Call(operand)),
            ])
            .End();
    }

    // Any other second sequence is read as the reference reads it, into its set, and the flags from that.
    private static TypeBuilder<FileBuilder> Flagged(TypeBuilder<FileBuilder> type)
    {
        var made = NodeFactory.New(Cs.Generic("global::System.Collections.Generic.HashSet", Element), Cs.Id(Operand));
        var value = Cs.Id("value");
        var flag = NodeFactory.Index(Cs.Id(Seen), ByteFlags.Code(Element, value));
        CsStatement Marked(CsExpression source) => Cs.ForEach(Element, "item", source, Cs.Body(
        [
            Cs.Local(Element, "value", Cs.Id("item")),
            Cs.Statement(Cs.Assign(flag, Cs.Literal(true))),
        ]));
        return type.Method(Cs.Type("void"), Flags).Internal().Static().Generic("T")
            .Parameter(Cs.Generic("global::System.Span", Cs.Type("bool")), Seen)
            .Parameter(Cs.Generic(Items, Element), Operand)
            .Body(
            [
                OfArray([Marked(Cs.Id(Array)), Cs.Return()]),
                OfList([Marked(Cs.Id(Listed)), Cs.Return()]),
                Marked(made),
            ])
            .End();
    }

    private static CsStatement OfArray(CsStatement[] body) => Cs.If(
        NodeFactory.Is(Cs.Id(Operand), Cs.DeclarationPattern(Cs.Array(Element), Array)),
        Cs.Body(body));

    // A list of exactly that class: a subclass may enumerate by its own methods.
    private static CsStatement OfList(CsStatement[] body)
    {
        var list = Cs.Generic("global::System.Collections.Generic.List", Element);
        var given = NodeFactory.Is(Cs.Id(Operand), Cs.DeclarationPattern(list, Listed));
        var exact = Cs.Binary(CsOperator.Equal, Cs.Id(Listed).Member("GetType").Call(), NodeFactory.TypeOf(list));
        return Cs.If(Cs.Binary(CsOperator.AndAlso, given, exact), Cs.Body(body));
    }
}

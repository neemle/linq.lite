using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The members common to the structs that stand for the source of a generated root.
internal static class RootItems
{
    public const string Index = "index";
    public const string Length = "Length";
    public const string Walk = "Walk";
    public const string CopyTo = "CopyTo";
    public const string Rebuilt = "Rebuilt";
    public const string Destination = "destination";

    // One struct per kind the document reads, as the root or as an operand.
    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape) =>
        OperandBuilder.Stages(shape)
            .Select(stage => shape.Plan.Stages[stage].OperandRoot!.Value)
            .Prepend(shape.Plan.Root)
            .Where(RootTraits.Generated)
            .Distinct()
            .Select(kind => kind == RootKind.Range ? RangeItems.Declaration(shape) : RepeatItems.Declaration(shape));

    public static CsType Type(ChainPlan plan) => Type(plan.Root, plan.ElementType, plan.TypeParameters.Length > 0);

    public static CsType Type(RootKind kind, string element, bool generic) => kind == RootKind.Range
        ? RangeItems.Type(generic ? TypeText.Parse(element) : null)
        : Cs.Generic(RepeatItems.Name, TypeText.Parse(element));

    public static TypeBuilder<TParent> Held<TParent>(
        TypeBuilder<TParent> type,
        params (CsType Type, string Name)[] fields)
    {
        foreach (var (held, name) in fields)
        {
            type = type.Field(held, name).Private().ReadOnly().End();
        }

        var constructor = type.Constructor().Public();
        foreach (var (held, name) in fields)
        {
            constructor = constructor.Parameter(held, name[1..]);
        }

        return constructor.Body(
            [.. fields.Select(field => Cs.Statement(Cs.Assign(Cs.Id(field.Name), Cs.Id(field.Name[1..]))))]).End();
    }

    public static CsProperty Getter(CsType type, string name, CsExpression value) => new(type, name)
    {
        Modifiers = new Values<string>(["public"]),
        Accessors = Read(value),
    };

    public static CsProperty Indexer(CsType type, CsExpression value) => new(type, "this")
    {
        IsIndexer = true,
        Modifiers = new Values<string>(["public"]),
        Parameters = new Values<CsParameter>([new CsParameter(Cs.Int, Index)]),
        Accessors = Read(value),
    };

    public static CsMethod Enumerated(CsType walk, params CsExpression[] passed) =>
        Method(walk, "GetEnumerator", [], Cs.Return(NodeFactory.New(walk, passed)));

    public static CsMethod MoveNext(CsExpression ended, params CsStatement[] step) => Method(
        Cs.Bool,
        "MoveNext",
        [],
        [Cs.If(ended, Cs.Body(Cs.Return(Cs.Literal(false)))), .. step, Cs.Return(Cs.Literal(true))]);

    public static CsMethod Method(CsType type, string name, CsParameter[] parameters, params CsStatement[] body) =>
        new(type, name)
        {
            Modifiers = new Values<string>(["public"]),
            Attributes = new Values<CsAttribute>([SiteBuilder.Inlined()]),
            Parameters = new Values<CsParameter>(parameters),
            Body = Cs.Body(body),
        };

    private static Values<CsAccessor> Read(CsExpression value) => new(
    [
        new CsAccessor("get")
        {
            Attributes = new Values<CsAttribute>([SiteBuilder.Inlined()]),
            Body = Cs.Body(Cs.Return(value)),
        },
    ]);
}

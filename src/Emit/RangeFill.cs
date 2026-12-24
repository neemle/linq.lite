using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Writes value, value + 1, ... into a span: whole vectors while one fits, then one element at a time; it may wrap.
internal static class RangeFill
{
    public const string Name = "Fill";

    private const string Destination = "destination";
    private const string Value = "value";
    private const string At = "at";
    private const string End = "end";
    private const string Last = "last";
    private const string Current = "current";
    private const string Step = "step";
    private const string Vectors = "global::System.Numerics.Vector";

    private static CsType Vector => Cs.Generic(Vectors, Cs.Int);

    private static CsExpression First => NodeFactory
        .TypeReference(Cs.Type("global::System.Runtime.InteropServices.MemoryMarshal")).Member("GetReference");

    private static CsExpression Width => NodeFactory.TypeReference(Vector).Member("Count");

    public static CsMethod Method()
    {
        var length = Cs.Id(Destination).Member("Length");
        var fits = Cs.Binary(
            CsOperator.AndAlso,
            NodeFactory.TypeReference(Cs.Type(Vectors)).Member("IsHardwareAccelerated"),
            Cs.Binary(CsOperator.GreaterThanOrEqual, length, Width));
        return new CsMethod(Cs.Type("void"), Name)
        {
            Modifiers = new Values<string>(["public", "static"]),
            Parameters = new Values<CsParameter>(
            [
                new CsParameter(Cs.Generic("global::System.Span", Cs.Int), Destination),
                new CsParameter(Cs.Int, Value),
            ]),
            Body = Cs.Body(
                Reference(At, First.Call(Cs.Id(Destination))),
                Reference(End, Unsafe("Add").Call(To(At), length)),
                Cs.If(fits, Cs.Body(ByVectors())),
                Cs.While(Unsafe("IsAddressLessThan").Call(To(At), To(End)), Cs.Body(OneByOne()))),
        };
    }

    private static CsStatement[] ByVectors()
    {
        var current = Cs.Id(Current);
        var indices = NodeFactory.TypeReference(Vector).Member("Indices");
        var store = NodeFactory.TypeReference(Cs.Type(Vectors)).Member("StoreUnsafe");
        var next = Cs.Binary(CsOperator.Add, current, Cs.Id(Step));
        var past = Unsafe("IsAddressGreaterThan").Call(To(At), To(Last));
        return
        [
            Cs.Var(Current, Cs.Binary(CsOperator.Add, NodeFactory.New(Vector, Cs.Id(Value)), indices)),
            Cs.Var(Step, NodeFactory.New(Vector, Width)),
            Reference(Last, Unsafe("Subtract").Call(To(End), Width)),
            Cs.DoWhile(
                Cs.Body(
                    Cs.Statement(store.Call(current, To(At))),
                    Cs.Statement(Cs.Assign(current, next)),
                    Advance(Width)),
                Cs.Unary(CsOperator.Not, past)),
            Cs.Statement(Cs.Assign(Cs.Id(Value), NodeFactory.Index(current, Cs.Literal(0)))),
        ];
    }

    private static CsStatement[] OneByOne()
    {
        var value = Cs.Id(Value);
        var next = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, value, Cs.Literal(1)));
        return
        [
            Cs.Statement(Cs.Assign(Cs.Id(At), value)),
            Cs.Statement(Cs.Assign(value, next)),
            Advance(Cs.Literal(1)),
        ];
    }

    private static CsStatement Advance(CsExpression elements) => Cs.Statement(
        Cs.Assign(Cs.Id(At), NodeFactory.RefValue(Unsafe("Add").Call(To(At), elements))));

    private static CsStatement Reference(string name, CsExpression target) =>
        Cs.Local(Cs.Int, name, NodeFactory.RefValue(target)) with { VariableModifiers = CsVariableModifiers.Ref };

    private static CsExpression To(string name) => NodeFactory.Ref(Cs.Id(name));

    private static CsExpression Unsafe(string method) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe")).Member(method);
}

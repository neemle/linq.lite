using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A further sequence: an array by index, a filled exact List<T> by its struct enumerator, else by its enumerator.
internal sealed class ElementCursor(string name, string element)
{
    private const string Sequence = "global::System.Collections.Generic.IEnumerable";

    private const string Enumerator = "global::System.Collections.Generic.IEnumerator";

    private const string List = "global::System.Collections.Generic.List";

    private CsExpression Given => Cs.Id(name + "Given");

    private CsExpression Array => Cs.Id(name + "Array");

    private CsExpression Listed => Cs.Id(name + "List");

    private CsExpression Walked => Cs.Id(name + "Walked");

    private CsExpression Other => Cs.Id(name + "Other");

    private CsExpression At => Cs.Id(name + "At");

    public IReadOnlyList<CsStatement> Opened(CsExpression source)
    {
        var item = TypeText.Parse(element);
        var array = TypeSpelling.ArrayOf(item);
        var list = Cs.Generic(List, item);
        var exact = NodeFactory.TypeOf(Cs.Generic(List, TypeText.ErasedType(element)));
        var filled = Cs.Binary(
            CsOperator.NotEqual, NodeFactory.Cast(list, Given).Member("Count"), Cs.Literal(0));
        var listed = Cs.Binary(
            CsOperator.AndAlso, Cs.Binary(CsOperator.Equal, Given.Member("GetType").Call(), exact), filled);
        var neither = Cs.Binary(CsOperator.AndAlso, Missing(Array), Missing(Listed));
        return
        [
            Cs.Local(Cs.Generic(Sequence, item), name + "Given", source),
            Cs.Local(Cs.Nullable(array), name + "Array", NodeFactory.As(array, Given)),
            Cs.Local(Cs.Nullable(list), name + "List",
                NodeFactory.Conditional(listed, NodeFactory.Cast(list, Given), Cs.Literal(null))),
            Cs.Local(NodeFactory.Enumerator(list), name + "Walked",
                NodeFactory.Conditional(Held(Listed), Listed.Member("GetEnumerator").Call(), NodeFactory.Default())),
            Cs.Local(Cs.Nullable(Cs.Generic(Enumerator, item)), name + "Other",
                NodeFactory.Conditional(neither, Given.Member("GetEnumerator").Call(), Cs.Literal(null))),
            NodeFactory.Int(name + "At", Cs.Literal(0)),
        ];
    }

    public CsExpression More() => NodeFactory.Conditional(
        Held(Array),
        Cs.Binary(CsOperator.LessThan, At, Array.Member("Length")),
        NodeFactory.Conditional(
            Held(Listed), Walked.Member("MoveNext").Call(), Rest().Member("MoveNext").Call()));

    public CsExpression Current() => NodeFactory.Conditional(
        Held(Array),
        NodeFactory.Index(Array, Arithmetic.Taken(At)),
        NodeFactory.Conditional(Held(Listed), Walked.Member("Current"), Rest().Member("Current")));

    public CsStatement Disposal() =>
        Cs.If(Held(Other), Cs.Body(Cs.Statement(Other.Member("Dispose").Call())));

    private CsExpression Rest() => NodeFactory.NullForgiving(Other);

    private static CsExpression Held(CsExpression value) =>
        Cs.Binary(CsOperator.NotEqual, value, Cs.Literal(null));

    private static CsExpression Missing(CsExpression value) =>
        Cs.Binary(CsOperator.Equal, value, Cs.Literal(null));
}

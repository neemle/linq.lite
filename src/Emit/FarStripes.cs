using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The stripes without a JIT: each is a cell on the heap behind a GC handle, so a site brings no reference static.
internal static class FarStripes
{
    private const string Cell = "Cell";
    private const string Cells = "Cells";
    private const string Carried = "TCarrier";
    private const string Held = "Free";
    private const string At = "At";
    private const string Plant = "Plant";
    private const string Handle = "handle";
    private const string Home = "home";
    private const string Seen = "at";
    private const string Made = "made";
    private const string Created = "cell";

    private const string Interop = "global::System.Runtime.InteropServices.";

    private const string Threading = "global::System.Threading.";

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        CsType carrier,
        string name,
        IEnumerable<string> parameters)
    {
        var far = type.Class(name).Internal().Static();
        foreach (var parameter in parameters)
        {
            far = far.Generic(parameter);
        }

        for (var stripe = 0; stripe < SlotStripes.Count; stripe++)
        {
            far = far.Field(Address(), SlotStripes.Handle + stripe).Internal().Static().End();
        }

        var slot = Cs.Nullable(carrier);
        return far.Method(slot.Ref(false), SlotStripes.Take).Internal().Static()
            .Attribute(SiteBuilder.Impl("NoInlining"))
            .Parameter(slot, Home, "ref")
            .Body(SlotStripes.ByThread(stripe => Reached(carrier, stripe))).End().End();
    }

    public static IEnumerable<CsTypeDeclaration> Declarations() => [CellType(), CellsType()];

    private static CsStatement Reached(CsType carrier, int stripe) => Cs.Return(NodeFactory.RefValue(
        NodeFactory.GenericName(Cells, [carrier]).Member(At).Call(
            NodeFactory.Ref(Cs.Id(SlotStripes.Handle + stripe)),
            NodeFactory.Ref(Cs.Id(Home)))));

    private static CsTypeDeclaration CellType() =>
        Cs.Document(Emitter.Version).Class(Cell).Modifier("file").Sealed().Generic(Carried)
            .Field(Cs.Nullable(Cs.TypeParameter(Carried)), Held).Internal().End()
            .End().Build().Types[0];

    // No class constraint: a reflection walk of the consumer's assembly may close a generic class over any type.
    private static CsTypeDeclaration CellsType()
    {
        var type = Cs.Document(Emitter.Version).Class(Cells).Modifier("file").Static().Generic(Carried);
        var slot = Cs.Nullable(Cs.TypeParameter(Carried));
        type = type.Method(slot.Ref(false), At).Internal().Static()
            .Parameter(Address(), Handle, "ref")
            .Parameter(slot, Home, "ref")
            .Body(Found()).End();
        return type.Method(slot.Ref(false), Plant).Private().Static()
            .Attribute(SiteBuilder.Impl("NoInlining"))
            .Parameter(Address(), Handle, "ref")
            .Parameter(slot, Home, "ref")
            .Body(Planted()).End()
            .End().Build().Types[0];
    }

    private static CsStatement[] Found()
    {
        var at = Cs.Id(Seen);
        var there = Rooted().Member("FromIntPtr").Call(at).Member("Target").Member(Held);
        var planted = Cs.Id(Plant).Call(NodeFactory.Ref(Cs.Id(Handle)), NodeFactory.Ref(Cs.Id(Home)));
        return
        [
            Cs.Var(Seen, Static(Threading + "Volatile", "Read", NodeFactory.Ref(Cs.Id(Handle)))),
            Cs.If(
                Cs.Binary(CsOperator.NotEqual, at, None()),
                Cs.Body(Cs.Return(NodeFactory.RefValue(there)))),
            Cs.Return(NodeFactory.RefValue(planted)),
        ];
    }

    // A strong handle never dies, so a collectible carrier keeps the one slot; a stripe another thread won does too.
    private static CsStatement[] Planted()
    {
        var home = Cs.Return(NodeFactory.RefValue(Cs.Id(Home)));
        var cell = Cs.Id(Created);
        var made = Cs.Id(Made);
        var lost = Cs.Binary(
            CsOperator.NotEqual,
            Static(
                Threading + "Interlocked",
                "CompareExchange",
                NodeFactory.Ref(Cs.Id(Handle)),
                Rooted().Member("ToIntPtr").Call(made),
                None()),
            None());
        return
        [
            Cs.If(NodeFactory.TypeOf(Cs.TypeParameter(Carried)).Member("IsCollectible"), Cs.Body(home)),
            Cs.Var(Created, NodeFactory.New(CellOf())),
            Cs.Var(Made, NodeFactory.New(Handled(), cell)),
            Cs.If(lost, Cs.Body(Cs.Statement(made.Member("Dispose").Call()), home)),
            Cs.Return(NodeFactory.RefValue(cell.Member(Held))),
        ];
    }

    // Not a zero: before C# 9 the handle is a System.IntPtr, which no number converts to.
    private static CsExpression None() => NodeFactory.Default();

    private static CsType Address() => Cs.Type(FrameworkNames.NativeInteger);

    private static CsType CellOf() => Cs.Generic(Cell, Cs.TypeParameter(Carried));

    private static CsType Handled() => Cs.Generic(Interop + "GCHandle", CellOf());

    private static CsExpression Rooted() => NodeFactory.TypeReference(Handled());

    private static CsExpression Static(string type, string method, params CsExpression[] arguments) =>
        NodeFactory.TypeReference(Cs.Type(type)).Member(method).Call(arguments);
}

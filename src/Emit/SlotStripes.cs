using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

public static class SlotStripes
{
    public const int Count = 8;
    public const int Apart = 16;
    public const string Take = "Slot";
    public const string Put = "Home";
    public const string Free = "s_free";
    public const string Flag = "s_wide";
    public const string Owner = "s_owner";
    public const string Wide = "Wide";
    public const string Pad = "_pad";

    public static CsExpression Exchange(CsExpression slot) =>
        Static("Threading.Interlocked", "Exchange", NodeFactory.Ref(slot), Cs.Literal(null));

    public static CsStatement Release(CsExpression slot, CsExpression chain) =>
        Cs.Statement(Static("Threading.Volatile", "Write", NodeFactory.Ref(slot), chain));

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        CsType carrier,
        string suffix,
        CsExpression? shared = null)
    {
        var slot = Cs.Nullable(carrier);
        type = type.Field(slot, Free + suffix).Internal().Static().End()
            .Field(Cs.Type("bool"), Flag + suffix).Internal().Static().End()
            .Field(Cs.Type("int"), Owner + suffix).Internal().Static().End();
        if (shared is null)
        {
            type = Stripes(Open(type, Wide + suffix, []), slot);
        }

        var wide = shared ?? Cs.Id(Wide + suffix);
        return Home(Taker(type, slot, suffix, wide), slot, suffix, wide);
    }

    public static TypeBuilder<FileBuilder> Declare(
        TypeBuilder<FileBuilder> type,
        CsType carrier,
        IEnumerable<string> parameters) =>
        Stripes(Open(type, Wide, [.. parameters, ChainShape.SiteTag]), Cs.Nullable(carrier));

    private static TypeBuilder<TypeBuilder<FileBuilder>> Open(
        TypeBuilder<FileBuilder> type,
        string name,
        IEnumerable<string> parameters)
    {
        var wide = type.Class(name).Internal().Static().Attribute(Layout());
        foreach (var parameter in parameters)
        {
            wide = wide.Generic(parameter);
        }

        return wide;
    }

    private static TypeBuilder<FileBuilder> Stripes(TypeBuilder<TypeBuilder<FileBuilder>> wide, CsType slot)
    {
        for (var stripe = 0; stripe < Count; stripe++)
        {
            wide = wide.Field(slot, Free + stripe).Internal().Static().End();
            wide = wide.Add(Padding(wide, stripe));
        }

        var sections = Enumerable.Range(0, Count).Select(stripe => Cs.Section(
            Cs.Body(Cs.Return(NodeFactory.RefValue(Cs.Id(Free + stripe)))),
            stripe == Count - 1 ? Cs.Default() : Cs.Case(Cs.Literal(stripe), null)));
        var which = Cs.Binary(CsOperator.BitwiseAnd, ThreadId(), Cs.Literal(Count - 1));
        return wide.Method(slot.Ref(false), Take).Internal().Static()
            .Attribute(SiteBuilder.Impl("NoInlining"))
            .Body(Cs.Switch(which, [.. sections])).End().End();
    }

    private static CsField Padding(TypeBuilder<TypeBuilder<FileBuilder>> wide, int stripe) =>
        wide.Field(Cs.Nullable(Cs.Type("object")), Pad + stripe + "_1").Internal().Static().Build() with
        {
            AdditionalVariables = new Values<CsVariableDeclarator>(
                Enumerable.Range(2, Apart - 2).Select(pad => Cs.Variable(Pad + stripe + "_" + pad, null))),
        };

    private static CsAttribute Layout() => Cs.Attribute(
        Cs.Type("global::System.Runtime.InteropServices.StructLayoutAttribute"),
        Cs.Arg(NodeFactory.TypeReference(Cs.Type("global::System.Runtime.InteropServices.LayoutKind")).Member("Auto")));

    private static TypeBuilder<FileBuilder> Taker(
        TypeBuilder<FileBuilder> type,
        CsType slot,
        string suffix,
        CsExpression wide)
    {
        var owner = Cs.Id(Owner + suffix);
        var free = Cs.Id(Free + suffix);
        var flag = Cs.Id(Flag + suffix);
        var open = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.NotEqual, Cs.Id("owner"), Cs.Literal(0)),
            Cs.Binary(CsOperator.Equal, Static("Threading.Volatile", "Read", NodeFactory.Ref(free)), Cs.Literal(null)));
        var other = Cs.Body(
            Cs.If(open, Cs.Body(Cs.Statement(Cs.Assign(flag, Cs.Literal(true))), Widened(wide))),
            Cs.Statement(Cs.Assign(owner, Cs.Id("id"))));
        return type.Method(slot.Ref(false), Take + suffix).Internal().Static()
            .Attribute(SiteBuilder.Impl("AggressiveInlining"))
            .Body(
                Cs.If(flag, Cs.Body(Widened(wide))),
                NodeFactory.Int("id", ThreadId()),
                NodeFactory.Int("owner", owner),
                Cs.If(Cs.Binary(CsOperator.NotEqual, Cs.Id("owner"), Cs.Id("id")), other),
                Cs.Return(NodeFactory.RefValue(free))).End();
    }

    private static TypeBuilder<FileBuilder> Home(
        TypeBuilder<FileBuilder> type,
        CsType slot,
        string suffix,
        CsExpression wide) =>
        type.Method(slot.Ref(false), Put + suffix).Internal().Static()
            .Attribute(SiteBuilder.Impl("AggressiveInlining"))
            .Body(
                Cs.If(Cs.Id(Flag + suffix), Cs.Body(Widened(wide))),
                Cs.Return(NodeFactory.RefValue(Cs.Id(Free + suffix)))).End();

    private static CsStatement Widened(CsExpression wide) =>
        Cs.Return(NodeFactory.RefValue(wide.Member(Take).Call()));

    private static CsExpression ThreadId() => NodeFactory.TypeReference(Cs.Type("global::System.Environment"))
        .Member("CurrentManagedThreadId");

    private static CsExpression Static(string type, string method, params CsExpression[] arguments) =>
        NodeFactory.TypeReference(Cs.Type("global::System." + type)).Member(method).Call(arguments);
}

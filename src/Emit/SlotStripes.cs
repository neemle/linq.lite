using System;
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
    public const string Later = "Pass";
    public const string Miss = "Missed";
    public const string Return = "Returned";
    public const string Free = "s_free";
    public const string Mark = "s_mark";
    public const string Wide = "Wide";
    public const string Pad = "_pad";
    public const string Far = "Far";
    public const string Handle = "s_h";

    // The object overload: the generic one, shared over reference types, looks its type up on every x64 JIT call.
    public static CsExpression Exchange(CsType held, CsExpression slot)
    {
        var kept = Cs.Nullable(held);
        var place = Reinterpreting().Generic(kept, Cs.Nullable(Cs.Type("object"))).Call(NodeFactory.Ref(slot));
        var taken = Static("Threading.Interlocked", "Exchange", NodeFactory.Ref(place), Cs.Literal(null));
        return Reinterpreting().Generic(kept).Call(taken);
    }

    private static CsExpression Reinterpreting() => NodeFactory
        .TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"))
        .Member("As");

    public static CsStatement Release(CsExpression slot, CsExpression chain) =>
        Cs.Statement(Static("Threading.Volatile", "Write", NodeFactory.Ref(slot), chain));

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        CsType carrier,
        string suffix,
        Func<string, CsExpression>? shared = null)
    {
        var slot = Cs.Nullable(carrier);
        type = type.Field(slot, Free + suffix).Internal().Static().End()
            .Field(Cs.Type("int"), Mark + suffix).Internal().Static().End();
        if (shared is null)
        {
            type = FarStripes.AddTo(Stripes(Open(type, Wide + suffix, []), slot), carrier, Far + suffix, []);
        }

        var wide = (shared?.Invoke(Wide) ?? Cs.Id(Wide + suffix)).Member(Take).Call();
        var far = (shared?.Invoke(Far) ?? Cs.Id(Far + suffix)).Member(Take);
        return Accessors(type, new SlotGate(slot, suffix, wide, far), shared is not null);
    }

    public static TypeBuilder<FileBuilder> Declare(
        TypeBuilder<FileBuilder> type,
        CsType carrier,
        IEnumerable<string> parameters)
    {
        string[] tagged = [.. parameters, ChainShape.SiteTag];
        return FarStripes.AddTo(Stripes(Open(type, Wide, tagged), Cs.Nullable(carrier)), carrier, Far, tagged);
    }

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

        return wide.Method(slot.Ref(false), Take).Internal().Static()
            .Attribute(SiteBuilder.Impl("NoInlining"))
            .Body(ByThread(stripe => Cs.Return(NodeFactory.RefValue(Cs.Id(Free + stripe))))).End().End();
    }

    internal static CsStatement ByThread(Func<int, CsStatement> answer)
    {
        var sections = Enumerable.Range(0, Count).Select(stripe => Cs.Section(
            Cs.Body(answer(stripe)),
            stripe == Count - 1 ? Cs.Default() : Cs.Case(Cs.Literal(stripe), null)));
        var which = Cs.Binary(CsOperator.BitwiseAnd, ThreadId(), Cs.Literal(Count - 1));
        return Cs.Switch(which, [.. sections]);
    }

    private static CsField Padding(TypeBuilder<TypeBuilder<FileBuilder>> wide, int stripe) =>
        wide.Field(Cs.Nullable(Cs.Type("object")), Pad + stripe + "_1").Internal().Static().Build() with
        {
            AdditionalVariables = new Values<CsVariableDeclarator>(
                Enumerable.Range(2, Apart - 2).Select(pad => Cs.Variable(Pad + stripe + "_" + pad, null))),
        };

    private static CsAttribute Layout() => Cs.Attribute(
        Cs.Type("global::System.Runtime.InteropServices.StructLayoutAttribute"),
        Cs.AttributeArgument(NodeFactory
            .TypeReference(Cs.Type("global::System.Runtime.InteropServices.LayoutKind"))
            .Member("Auto")));

    private static TypeBuilder<FileBuilder> Accessors(
        TypeBuilder<FileBuilder> type,
        SlotGate gate,
        bool passes)
    {
        type = Accessor(type, gate, Take, "AggressiveInlining", gate.Unless(gate.Empty, gate.Call(Miss)));
        type = Accessor(type, gate, Put, "AggressiveInlining", gate.Unless(gate.Marked, gate.Call(Return)));
        type = passes
            ? Accessor(type, gate, Later, "AggressiveInlining", gate.Unless(gate.Open, gate.Widened))
            : type;
        type = Accessor(type, gate, Miss, "NoInlining", gate.Missed(ThreadId()));
        return Accessor(type, gate, Return, "NoInlining", gate.Returned(ThreadId()));
    }

    private static TypeBuilder<FileBuilder> Accessor(
        TypeBuilder<FileBuilder> type,
        SlotGate gate,
        string name,
        string option,
        CsStatement[] body) =>
        type.Method(gate.Slot.Ref(false), name + gate.Suffix).Internal().Static()
            .Attribute(SiteBuilder.Impl(option))
            .Body(body).End();

    private static CsExpression ThreadId() => NodeFactory.TypeReference(Cs.Type("global::System.Environment"))
        .Member("CurrentManagedThreadId");

    internal static CsExpression Read(CsExpression slot) =>
        Static("Threading.Volatile", "Read", NodeFactory.Ref(slot));

    private static CsExpression Static(string type, string method, params CsExpression[] arguments) =>
        NodeFactory.TypeReference(Cs.Type("global::System." + type)).Member(method).Call(arguments);
}

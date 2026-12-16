using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The free slot of a slot class: Count static stripe fields, 128 bytes apart, and a method for the stripe of a thread.
internal static class SlotStripes
{
    public const int Count = 8;
    public const int Apart = 16;
    public const string Method = "Slot";

    private const string Prefix = "s_free";
    private const string Pad = "_pad";

    public static CsExpression Take(CsExpression slot) =>
        Interlocked("Exchange", NodeFactory.Ref(slot), Cs.Literal(null));

    public static CsStatement Put(CsExpression slot, CsExpression chain) =>
        Cs.Statement(Volatile("Write", NodeFactory.Ref(slot), chain));

    public static string Stripe(int stripe) => Prefix + stripe;

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, CsType carrier)
    {
        var slot = Cs.Nullable(carrier);
        for (var stripe = 0; stripe < Count; stripe++)
        {
            type = Field(type, slot, Stripe(stripe));
            for (var pad = 1; pad < Apart; pad++)
            {
                type = Padding(type, Pad + stripe + "_" + pad);
            }
        }

        return Accessor(type, slot, Method, Stripe);
    }

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        CsType carrier,
        IReadOnlyList<int> sites)
    {
        var slot = Cs.Nullable(carrier);
        for (var stripe = 0; stripe < Count; stripe++)
        {
            foreach (var site in sites)
            {
                type = Field(type, slot, Stripe(site, stripe));
            }

            for (var pad = sites.Count; pad < Apart; pad++)
            {
                type = Padding(type, Pad + stripe + "_" + pad);
            }
        }

        foreach (var site in sites)
        {
            var captured = site;
            type = Accessor(type, slot, Method + site, stripe => Stripe(captured, stripe));
        }

        return type;
    }

    public static string Stripe(int site, int stripe) => Prefix + site + "_" + stripe;

    private static TypeBuilder<FileBuilder> Field(TypeBuilder<FileBuilder> type, CsType slot, string name) =>
        type.Field(slot, name).Internal().Static().End();

    private static TypeBuilder<FileBuilder> Padding(TypeBuilder<FileBuilder> type, string name) =>
        type.Field(Cs.Nullable(Cs.Type("object")), name).Internal().Static().Initialize(Cs.Literal(null)).End();

    private static TypeBuilder<FileBuilder> Accessor(
        TypeBuilder<FileBuilder> type,
        CsType slot,
        string name,
        Func<int, string> field)
    {
        var sections = Enumerable.Range(0, Count).Select(stripe => Cs.Section(
            Cs.Body(Cs.Return(NodeFactory.RefValue(Cs.Id(field(stripe))))),
            stripe == Count - 1 ? Cs.Default() : Cs.Case(Cs.Literal(stripe), null)));
        var thread = NodeFactory.TypeReference(Cs.Type("global::System.Environment")).Member("CurrentManagedThreadId");
        var which = Cs.Binary(CsOperator.BitwiseAnd, thread, Cs.Literal(Count - 1));
        return type.Method(slot.Ref(false), name).Internal().Static()
            .Attribute(SiteBuilder.Inlined())
            .Body(Cs.Switch(which, [.. sections])).End();
    }

    private static CsExpression Interlocked(string method, params CsExpression[] arguments) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Threading.Interlocked")).Member(method).Call(arguments);

    private static CsExpression Volatile(string method, params CsExpression[] arguments) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Threading.Volatile")).Member(method).Call(arguments);
}

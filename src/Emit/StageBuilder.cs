using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class StageBuilder
{
    private const string Chain = "chain";
    private const string Prefix = "prefix";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape, int stage)
    {
        var method = Signature(type, shape, stage, shape.Method(stage));
        method = shape.PerSite
            ? method.Attribute(LocationAttribute.Usage(shape.Plan.Stages[stage].Location))
            : method.Parameter(Cs.Nullable(shape.Carrier), ChainShape.SlotName, "ref");
        return method.Body([.. Statements(shape, stage, shape.ArgumentName(stage))]).End();
    }

    public static MethodBuilder<TypeBuilder<FileBuilder>> Signature(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        string name)
    {
        var method = type
            .Method(shape.SignatureSequence(stage + 1), name).Public().Static()
            .Parameter(shape.SignatureSequence(stage), "source", "this")
            .Parameter(shape.SignatureDelegate(stage), shape.ArgumentName(stage));
        foreach (var parameter in shape.StageParameters(stage))
        {
            method = method.Generic(parameter);
        }

        return method;
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, int stage, string argument)
    {
        if (shape.Pushes && stage >= shape.Stages)
        {
            return Tail(shape, stage, argument);
        }

        var carrier = shape.CarrierOf(stage);
        if (carrier.HeldWheres.Contains(stage))
        {
            return StepInterface.Interceptor(carrier, stage, argument);
        }

        if (carrier.Level > 1 && carrier.SelectStage == stage)
        {
            return StepInterface.Chained(shape.Carriers[carrier.Level - 2], stage, argument);
        }

        if (shape.Prefix is { } prefix && stage > 0 && stage == prefix.Stages)
        {
            return Conversion(carrier, prefix, stage, argument);
        }

        return stage == 0 ? First(carrier, argument) : Later(shape, stage, argument);
    }

    private static IEnumerable<CsStatement> Tail(ChainShape shape, int stage, string argument)
    {
        var up = Cs.Id("up");
        var chain = Cs.Id(Chain);
        var self = TailBuilder.Type(shape, stage);
        var input = SourceInterfaces.SourceOf(shape.SignatureText(stage));
        yield return Cs.Local(input, "up", NodeFactory.Cast(input, Cs.Id("source")));
        var release = Cs.Statement(up.Member(SourceInterfaces.Release).Call());
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(argument), Cs.Literal(null)),
            Cs.Body(release, Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(argument)))));
        var slot = TailBuilder.Slot(shape, stage);
        var created = NodeFactory.New(self);
        yield return Cs.Local(self, Chain, Cs.Binary(CsOperator.Coalesce, slot, created));
        yield return Cs.Statement(Cs.Assign(slot, Cs.Literal(null)));
        yield return Cs.Statement(Cs.Assign(chain.Member("_up"), up));
        yield return Store(shape, chain, stage, argument);
        yield return Cs.Return(chain);
    }

    private static IEnumerable<CsStatement> First(ChainShape shape, string argument)
    {
        yield return NullCheck("source");
        yield return NullCheck(argument);
        foreach (var statement in Acquire(shape))
        {
            yield return statement;
        }

        var chain = Cs.Id(Chain);
        var root = NodeFactory.Cast(shape.Root, Cs.Id("source"));
        yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), root));
        yield return Store(shape, chain, 0, argument);
        yield return Cs.Return(NodeFactory.NullForgiving(chain));
    }

    private static IEnumerable<CsStatement> Later(ChainShape shape, int stage, string argument)
    {
        var owner = shape.Owner(stage);
        var chain = Cs.Id(Chain);
        var source = NodeFactory.NullForgiving(Cs.Id("source"));
        yield return Cs.Local(owner.Carrier, Chain, NodeFactory.Cast(owner.Carrier, source));
        yield return ArgumentChecks.Releasing(owner, chain, argument);
        yield return Store(owner, chain, stage, argument);
        yield return Cs.Return(NodeFactory.NullForgiving(chain));
    }

    private static IEnumerable<CsStatement> Conversion(ChainShape shape, ChainShape prefix, int stage, string argument)
    {
        var source = Cs.Id(Prefix);
        var chain = Cs.Id(Chain);
        yield return Cs.Local(prefix.Carrier, Prefix, NodeFactory.Cast(prefix.Carrier, Cs.Id("source")));
        yield return ArgumentChecks.Releasing(prefix, source, argument);
        foreach (var statement in Acquire(shape))
        {
            yield return statement;
        }

        var from = source.Member(ChainShape.SourceFieldName);
        yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), from));
        for (var copied = 0; copied < stage; copied++)
        {
            var field = source.Member(prefix.Field(copied));
            yield return Cs.Statement(Cs.Assign(chain.Member(shape.Field(copied)), field));
        }

        yield return Store(shape, chain, stage, argument);
        foreach (var statement in CarrierRelease.Statements(prefix, source))
        {
            yield return statement;
        }

        yield return Cs.Return(chain);
    }

    public static IEnumerable<CsStatement> Acquire(ChainShape shape)
    {
        var created = NodeFactory.New(shape.Carrier);
        yield return Cs.Local(shape.Carrier, Chain, Cs.Binary(CsOperator.Coalesce, shape.FreeSlot, created));
        yield return Cs.Statement(Cs.Assign(shape.FreeSlot, Cs.Literal(null)));
    }

    public static CsStatement Store(ChainShape shape, CsExpression target, int stage, string argument)
    {
        var value = shape.NeedsCast(stage)
            ? NodeFactory.Cast(shape.Delegate(stage), NodeFactory.Cast(Cs.Type("object"), Cs.Id(argument)))
            : Cs.Id(argument);
        return Cs.Statement(Cs.Assign(target.Member(shape.Field(stage)), value));
    }

    private static CsStatement NullCheck(string name) =>
        Cs.Statement(Cs.Id("ArgumentNullException").Member("ThrowIfNull").Call(Cs.Id(name)));
}

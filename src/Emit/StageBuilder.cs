using System;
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
    private const string Level = "level";
    private const string Up = StepClass.Up;

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape, int stage)
    {
        var method = TakesInput(shape, stage)
            ? Signature(type, shape, stage, shape.Method(stage), Input(shape, stage))
            : Signature(type, shape, stage, shape.Method(stage));
        var body = Statements(shape, stage, shape.ArgumentName(stage));
        if (!shape.PerSite)
        {
            method = method.Parameter(Cs.Nullable(shape.RootLevel.Carrier), ChainShape.SlotName, "ref");
            return method.Body([.. body]).End();
        }

        method = method.Attribute(LocationAttribute.Usage(shape.Plan.Stages[stage].Location))
            .Attribute(SiteBuilder.Inlined());
        return method.Body([.. ImmutableSource.Opened(shape, stage), .. StandDown.Link(shape, stage), .. body])
            .End();
    }

    public static MethodBuilder<TypeBuilder<FileBuilder>> Signature(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        string name,
        (CsType Type, string Name)? input = null,
        bool asCalled = false)
    {
        var method = type.Method(shape.Yield(stage), name).Public().Static();
        method = input is { } taken
            ? method.Parameter(taken.Type, taken.Name)
            : ImmutableSource.Taken(shape, stage) && (asCalled || shape.PerSite)
                ? method.Parameter(shape.Plan.Collection!.Type(shape.SignatureText(0)), ImmutableSource.Name, "this")
                : method.Parameter(shape.Taken(stage), shape.SourceName(stage), "this");
        if (asCalled && shape.Plan.Stages[stage].Origin is not null)
        {
            method = method.Parameter(Cs.Type("int"), FromEndLink.Count);
        }
        else if (shape.HasArgument(stage))
        {
            method = method.Parameter(shape.SignatureArgument(stage), shape.ArgumentName(stage));
        }

        foreach (var argument in shape.Plan.Stages[stage].Rest)
        {
            method = method.Parameter(TypeText.Parse(argument.Type), argument.ParamName);
        }

        foreach (var parameter in shape.StageParameters(stage))
        {
            method = method.Generic(parameter);
        }

        return method;
    }

    public static bool TakesInput(ChainShape shape, int stage) =>
        EmptyArray.InInterceptor(shape) || (!shape.PerSite && stage > 0 && shape.LeavesAtTheLink);

    public static (CsType Type, string Name) Input(ChainShape shape, int stage)
    {
        if (shape.Enters(stage))
        {
            return (shape.Root, ChainShape.ItemsName);
        }

        var input = shape.ObjectOf(Math.Max(stage - 1, 0));
        return (input.Carrier, input == shape.ObjectOf(stage) ? Chain : Up);
    }

    public static CsType InputType(ChainShape shape, int stage) => shape.Layered && stage > shape.FirstSelect
        ? StepClass.Of(shape.SignatureText(stage))
        : shape.ObjectOf(stage - 1).Carrier;

    private static IEnumerable<CsStatement> Statements(ChainShape shape, int stage, string argument)
    {
        if (!shape.Layered)
        {
            return Linked(shape, shape, stage, argument);
        }

        if (stage > shape.FirstSelect)
        {
            return StepClass.Link(shape, stage, argument);
        }

        if (stage < shape.FirstSelect)
        {
            return Linked(shape, shape.Prefix!, stage, argument);
        }

        return shape.Enters(stage)
            ? shape.Upstream is null ? First(shape.RootLevel, argument) : Continued(shape.RootLevel, argument)
            : Conversion(shape, shape.RootLevel, stage, argument);
    }

    private static IEnumerable<CsStatement> Linked(ChainShape shape, ChainShape chain, int stage, string argument)
    {
        var target = chain.ObjectOf(stage);
        if (shape.Enters(stage))
        {
            return First(target, argument);
        }

        var input = chain.ObjectOf(Math.Max(stage - 1, 0));
        return input == target
            ? Later(shape, target, stage, argument)
            : Successor(shape, input, target, stage, argument);
    }

    public static IEnumerable<CsStatement> Entered(ChainShape shape, string argument)
    {
        foreach (var statement in Checked(shape, argument))
        {
            yield return statement;
        }

        if (shape.LeavesIndexedLists)
        {
            yield return ForeignList.IndexedFirst(shape);
        }

        if (shape.SortsAtRunTime)
        {
            yield return RunTimeRoot.Declined(shape);
        }
    }

    private static IEnumerable<CsStatement> Checked(ChainShape shape, string argument)
    {
        yield return ArgumentChecks.Rejected(shape.SourceName(0));
        if (shape.IsChecked(0))
        {
            yield return ArgumentChecks.Rejected(argument);
        }
        else if (shape.Counted(0) && shape.MayCollapse(0) && shape.Plan.Stages[0].Operator == OperatorKind.Take)
        {
            yield return WindowBounds.EmptyTake(shape, 0, argument);
        }
        else if (shape.IsRange(0))
        {
            yield return RangeBounds.EmptyAtTheLink(argument, [Cs.Return(EmptyArray.Result(shape, 0))]);
        }
        else if (shape.IsSize(0))
        {
            yield return ArgumentChecks.BelowOne(argument);
        }

        foreach (var name in shape.CheckedRest(0))
        {
            yield return ArgumentChecks.Rejected(name);
        }

        if (EmptyArray.Applies(shape))
        {
            yield return Cs.Local(shape.Root, ChainShape.ItemsName, shape.FromSource(Cs.Id(shape.SourceName(0))));
        }

        if (EmptyArray.OverArray(shape))
        {
            yield return EmptyArray.Guard(shape, 0, Cs.Id(ChainShape.ItemsName));
        }
    }

    private static IEnumerable<CsStatement> First(ChainShape shape, string argument)
    {
        if (shape.PerSite && shape.LeavesAtTheLink)
        {
            foreach (var statement in ForeignList.Link(shape, 0, argument))
            {
                yield return statement;
            }
        }

        if (!EmptyArray.InInterceptor(shape))
        {
            foreach (var statement in Entered(shape, argument))
            {
                yield return statement;
            }
        }

        var root = EmptyArray.Applies(shape)
            ? Cs.Id(ChainShape.ItemsName)
            : shape.FromSource(Cs.Id(shape.SourceName(0)));

        foreach (var statement in Acquire(shape))
        {
            yield return statement;
        }

        var chain = Cs.Id(Chain);
        yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), root));
        foreach (var statement in Stored(shape, shape, chain, 0, argument))
        {
            yield return statement;
        }

        yield return Returned(shape, 0, NodeFactory.NullForgiving(chain));
    }

    private static IEnumerable<CsStatement> Continued(ChainShape shape, string argument)
    {
        var chain = Cs.Id(Chain);
        return
        [
            .. StepClass.Taken(shape, 0, argument, shape.Root),
            StepClass.NullCheck(argument),
            .. Acquire(shape),
            Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), Cs.Id(Up))),
            Store(shape, chain, 0, argument),
            Cs.Return(chain),
        ];
    }

    private static IEnumerable<CsStatement> Later(ChainShape shape, ChainShape owner, int stage, string argument)
    {
        var chain = Cs.Id(Chain);
        foreach (var statement in Taken(shape, owner, stage, argument, Chain))
        {
            yield return statement;
        }

        foreach (var statement in Admitted(shape, owner, stage, argument, chain))
        {
            yield return statement;
        }

        foreach (var statement in Stored(shape, owner, chain, stage, argument))
        {
            yield return statement;
        }

        yield return Returned(shape, stage, NodeFactory.NullForgiving(chain));
    }

    public static IEnumerable<CsStatement> Stored(
        ChainShape shape,
        ChainShape owner,
        CsExpression chain,
        int stage,
        string argument) =>
        shape.Counted(stage) && !shape.AsWritten && !shape.Narrows(stage)
            ? CountState.Narrowed(shape, owner, stage, argument, chain)
        : shape.Counted(stage) && shape.Uniform
            ? RangeState.Narrowed(shape, owner, stage, argument, chain).Append(Store(owner, chain, stage, argument))
        : [.. shape.Holds(stage) ? [Store(owner, chain, stage, argument)] : Array.Empty<CsStatement>(),
            .. StoredRest(owner, chain, stage)];

    private static IEnumerable<CsStatement> StoredRest(ChainShape owner, CsExpression chain, int stage) =>
        owner.Plan.Stages[stage].Rest.Select((argument, at) => Cs.Statement(Cs.Assign(
            chain.Member(owner.RestField(stage, at)), Kept(owner, argument.Type, Cs.Id(argument.ParamName)))));

    private static CsExpression Kept(ChainShape owner, string type, CsExpression value) => owner.Names(type)
        ? Reinterpreted(TypeText.Parse(Erasure.Erased(type, owner.Plan.Unwritten!)), value)
        : value;

    private static CsStatement Returned(ChainShape shape, int stage, CsExpression chain) => Cs.Return(
        shape.Names(shape.ElementText(stage + 1)) ? Reinterpreted(shape.Yield(stage), chain) : chain);

    private static IEnumerable<CsStatement> Successor(
        ChainShape shape,
        ChainShape input,
        ChainShape target,
        int stage,
        string argument)
    {
        var up = Cs.Id(Up);
        var next = Cs.Id("next");
        foreach (var statement in Taken(shape, input, stage, argument, Up))
        {
            yield return statement;
        }

        foreach (var statement in Admitted(shape, input, stage, argument, up))
        {
            yield return statement;
        }

        yield return Cs.Local(Cs.Nullable(target.Carrier), "next", up.Member(StepClass.Spare));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, next, Cs.Literal(null)),
            Cs.Body(
                Cs.Statement(Cs.Assign(next, NodeFactory.New(target.Carrier))),
                Cs.Statement(Cs.Assign(next.Member(StepClass.Previous), up)),
                Cs.Statement(Cs.Assign(up.Member(StepClass.Spare), next))));
        foreach (var statement in Opened(shape, target, next, stage, argument))
        {
            yield return statement;
        }

        yield return Returned(shape, stage, next);
    }

    private static IEnumerable<CsStatement> Opened(
        ChainShape shape,
        ChainShape target,
        CsExpression next,
        int stage,
        string argument) => shape.Uniform
        ? Stored(shape, target, next, stage, argument)
        : [.. target.Holds(stage) ? [Store(target, next, stage, argument)] : Array.Empty<CsStatement>(),
            .. StoredRest(target, next, stage)];

    private static IEnumerable<CsStatement> Conversion(ChainShape shape, ChainShape root, int stage, string argument)
    {
        var prefix = shape.Prefix!;
        var source = Cs.Id(Prefix);
        var chain = Cs.Id(Chain);
        CsExpression Holder(int level) => CarrierRelease.Holder(prefix, source, level, Level);
        foreach (var statement in Taken(shape, prefix, stage, argument, Prefix))
        {
            yield return statement;
        }

        yield return ArgumentChecks.Releasing(prefix, source, argument);
        foreach (var statement in CarrierRelease.Walk(prefix, source, Level).Concat(Acquire(root)))
        {
            yield return statement;
        }

        yield return Cs.Statement(Cs.Assign(
            chain.Member(ChainShape.SourceFieldName),
            Holder(1).Member(ChainShape.SourceFieldName)));
        foreach (var statement in CountState.Copied(prefix, Holder, chain))
        {
            yield return statement;
        }

        foreach (var copied in Enumerable.Range(0, stage)
            .Where(copied => prefix.Holds(copied) && (shape.AsWritten || !prefix.Counted(copied))))
        {
            var field = Holder(prefix.HolderLevel(copied)).Member(prefix.Field(copied));
            yield return Cs.Statement(Cs.Assign(chain.Member(root.Field(copied)), field));
        }

        yield return Store(root, chain, stage, argument);
        foreach (var statement in CarrierRelease.Flatten(prefix, Holder))
        {
            yield return statement;
        }

        yield return Cs.Return(chain);
    }

    public static IEnumerable<CsStatement> Admitted(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain) => shape.IsSize(stage)
        ? [ArgumentChecks.BelowOne(argument, [.. CarrierRelease.Statements(owner, chain)])]
        : Narrowing(shape, owner, stage, argument, chain);

    private static IEnumerable<CsStatement> Narrowing(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain) =>
        shape.IsChecked(stage) && !shape.IsSequence(stage) ? Releasing(shape, owner, stage, argument, chain)
        : shape.IsSequence(stage)
            ?
            [
                ArgumentChecks.Releasing(owner, chain, argument),
                .. shape.AsksParts ? Handback.Link(shape, owner, stage, argument, chain) : [],
            ]
        : shape.Narrows(stage) ? RootNarrowing.Statements(shape, owner, stage, argument, chain)
        : Bounded(shape, owner, stage, argument, chain);

    private static IEnumerable<CsStatement> Bounded(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain) =>
        shape.Counted(stage) && shape.AsWritten
            ? shape.MayCollapse(stage) ? WindowBounds.Collapsing(shape, owner, stage, argument, chain) : []
        : shape.Plan.Stages[stage].Operator == OperatorKind.FannedTake ? Untaken(shape, owner, stage, argument, chain)
        : shape.Plan.Stages[stage].Operator == OperatorKind.Take && shape.MayCollapse(stage)
            ? [Cs.If(WindowBounds.Nothing(argument), CountState.Collapsed(shape, owner, stage, chain))]
        : [];

    // A Take of nothing reads nothing, so it hands on an empty sequence and no walk begins.
    private static CsStatement[] Untaken(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain) =>
        [
            Cs.If(WindowBounds.Nothing(argument), Cs.Body(
                [.. CarrierRelease.Statements(owner, chain), Cs.Return(EmptyArray.Result(shape, stage))])),
        ];

    private static IEnumerable<CsStatement> Releasing(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain) =>
        shape.CheckedRest(stage).Prepend(argument)
            .Select(name => ArgumentChecks.Releasing(owner, chain, name));

    private static IEnumerable<CsStatement> Taken(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        string name)
    {
        if (TakesInput(shape, stage))
        {
            yield break;
        }

        var source = Cs.Id(shape.SourceName(stage));
        if (shape.TakesReturned)
        {
            var returned = StandDown.Handed(shape, stage);
            foreach (var statement in ForeignList.Carried(source, owner.Carrier, name, returned))
            {
                yield return statement;
            }
        }
        else if (!EmptyArray.Applies(shape))
        {
            CsExpression held = NodeFactory.NullForgiving(source);
            var cast = NodeFactory.Cast(
                owner.Carrier,
                shape.Names(shape.ConsumedText(stage)) ? NodeFactory.Cast(Cs.Type("object"), held) : held);
            yield return Cs.Local(owner.Carrier, name, cast);
        }
        else
        {
            yield return Cs.Local(Cs.Nullable(owner.Carrier), name, NodeFactory.As(owner.Carrier, source));
            yield return EmptyArray.Passed(shape, stage, argument, Cs.Id(name));
        }
    }

    public static IEnumerable<CsStatement> Acquire(ChainShape shape)
    {
        var created = NodeFactory.New(shape.Carrier);
        var taken = SlotStripes.Exchange(shape.TakeSlot);
        yield return Cs.Local(shape.Carrier, Chain, Cs.Binary(CsOperator.Coalesce, taken, created));
    }

    public static CsStatement Store(ChainShape shape, CsExpression target, int stage, string argument)
    {
        var value = shape.IsGeneratedOperand(stage) ? OperandBuilder.Stored(shape, stage, argument)
            : !shape.IsDelegate(stage) && shape.NeedsCast(stage) ? Retyped(shape, stage, argument)
            : shape.IsSequence(stage) ? NodeFactory.Cast(shape.Delegate(stage), Cs.Id(argument))
            : shape.NeedsCast(stage) ? Reinterpreted(shape.Delegate(stage), Cs.Id(argument))
            : Kept(shape, shape.Plan.Stages[stage].ArgumentType, Cs.Id(argument));
        return Cs.Statement(Cs.Assign(target.Member(shape.Field(stage)), value));
    }

    private static CsExpression Retyped(ChainShape shape, int stage, string argument) => shape.IsSequence(stage)
        ? NodeFactory.Cast(shape.Delegate(stage), NodeFactory.Cast(Cs.Type("object"), Cs.Id(argument)))
        : InterfaceCall.Reinterpreted(argument, shape.SignatureText(stage), shape.Plan.Stages[stage].ArgumentType);

    // For a reference the carrier holds under another type that is the same one at run time.
    public static CsExpression Reinterpreted(CsType type, CsExpression value) =>
        NodeFactory.Generic("global::System.Runtime.CompilerServices.Unsafe", "As", type).Call(value);
}

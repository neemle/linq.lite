using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class EmissionRequirements
{
    private static readonly Dictionary<TerminalEmission, EmissionRequirement> Rows = new()
    {
        { TerminalEmission.FusedCount, EmissionRequirement.None },
        { TerminalEmission.FusedSum, EmissionRequirement.IntResult | EmissionRequirement.IntLastElement },
        { TerminalEmission.FusedToList, EmissionRequirement.None },
        { TerminalEmission.FusedCountPredicate, EmissionRequirement.PredicateArgument | EmissionRequirement.IntResult },
        { TerminalEmission.FusedAnyPredicate, EmissionRequirement.PredicateArgument | EmissionRequirement.BoolResult },
        { TerminalEmission.FusedAllPredicate, EmissionRequirement.PredicateArgument | EmissionRequirement.BoolResult },
        { TerminalEmission.AnyCheapLength, EmissionRequirement.BoolResult },
        { TerminalEmission.AnyFirstPass, EmissionRequirement.BoolResult },
        { TerminalEmission.FirstFound, EmissionRequirement.LastElementResult },
        { TerminalEmission.FirstOrDefaultFound, EmissionRequirement.NullableLastElementResult },
        { TerminalEmission.LastFromEnd, EmissionRequirement.LastElementResult },
        { TerminalEmission.LastOrDefaultFromEnd, EmissionRequirement.NullableLastElementResult },
        { TerminalEmission.LastAtEnd, EmissionRequirement.LastElementResult },
        { TerminalEmission.LastOrDefaultAtEnd, EmissionRequirement.NullableLastElementResult },
        { TerminalEmission.LastFullScan, EmissionRequirement.LastElementResult },
        { TerminalEmission.LastOrDefaultFullScan, EmissionRequirement.NullableLastElementResult },
        {
            TerminalEmission.FirstMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.FirstOrDefaultMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.NullableLastElementResult
        },
        {
            TerminalEmission.LastMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.LastOrDefaultMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.NullableLastElementResult
        },
        { TerminalEmission.SingleElement, EmissionRequirement.LastElementResult },
        { TerminalEmission.SingleOrDefaultElement, EmissionRequirement.NullableLastElementResult },
        {
            TerminalEmission.SingleMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.SingleOrDefaultMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.NullableLastElementResult
        },
        {
            TerminalEmission.ElementAtIndexed,
            EmissionRequirement.IndexArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.ElementAtOrDefaultIndexed,
            EmissionRequirement.IndexArgument | EmissionRequirement.NullableLastElementResult
        },
        {
            TerminalEmission.ElementAtCounted,
            EmissionRequirement.IndexArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.ElementAtOrDefaultCounted,
            EmissionRequirement.IndexArgument | EmissionRequirement.NullableLastElementResult
        },
        { TerminalEmission.ContainsValue, EmissionRequirement.ValueArgument | EmissionRequirement.BoolResult },
        { TerminalEmission.FusedToArray, EmissionRequirement.None },
        { TerminalEmission.FusedMin, EmissionRequirement.IntResult | EmissionRequirement.IntLastElement },
        { TerminalEmission.FusedMax, EmissionRequirement.IntResult | EmissionRequirement.IntLastElement },
        { TerminalEmission.FusedAggregate, EmissionRequirement.FormArguments },
        { TerminalEmission.FusedAggregateSeed, EmissionRequirement.FormArguments },
        { TerminalEmission.FusedAggregateSelector, EmissionRequirement.FormArguments },
        { TerminalEmission.WindowCount, EmissionRequirement.IntResult },
        { TerminalEmission.WindowSingle, EmissionRequirement.LastElementResult },
        { TerminalEmission.WindowSingleOrDefault, EmissionRequirement.NullableLastElementResult },
        {
            TerminalEmission.WindowLastMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.WindowLastOrDefaultMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.NullableLastElementResult
        },
        { TerminalEmission.WindowToList, EmissionRequirement.None },
        { TerminalEmission.WindowToArray, EmissionRequirement.None },
        { TerminalEmission.WindowContains, EmissionRequirement.ValueArgument | EmissionRequirement.BoolResult },
        { TerminalEmission.MappedWindowCount, EmissionRequirement.IntResult },
        { TerminalEmission.MappedWindowToList, EmissionRequirement.None },
        { TerminalEmission.MappedWindowToArray, EmissionRequirement.None },
        {
            TerminalEmission.MappedWindowContains,
            EmissionRequirement.ValueArgument | EmissionRequirement.BoolResult
        },
        { TerminalEmission.WrappedCount, EmissionRequirement.IntResult },
        { TerminalEmission.WrappedCountOver, EmissionRequirement.IntResult },
        { TerminalEmission.WrappedSum, EmissionRequirement.IntResult | EmissionRequirement.IntLastElement },
        { TerminalEmission.WrappedToList, EmissionRequirement.None },
        { TerminalEmission.WrappedToListCounted, EmissionRequirement.None },
        { TerminalEmission.WrappedToListBuffered, EmissionRequirement.None },
        { TerminalEmission.WrappedToListFilled, EmissionRequirement.None },
        { TerminalEmission.WrappedAnyCounted, EmissionRequirement.BoolResult },
        { TerminalEmission.WrappedAny, EmissionRequirement.BoolResult },
        { TerminalEmission.WrappedFirst, EmissionRequirement.LastElementResult },
        { TerminalEmission.WrappedFirstOrDefault, EmissionRequirement.NullableLastElementResult },
        { TerminalEmission.WrappedLast, EmissionRequirement.LastElementResult },
        { TerminalEmission.WrappedLastOrDefault, EmissionRequirement.NullableLastElementResult },
        {
            TerminalEmission.WrappedElementAt,
            EmissionRequirement.IndexArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.WrappedElementAtOrDefault,
            EmissionRequirement.IndexArgument | EmissionRequirement.NullableLastElementResult
        },
        { TerminalEmission.WrappedContains, EmissionRequirement.ValueArgument | EmissionRequirement.BoolResult },
        { TerminalEmission.WrappedToArray, EmissionRequirement.None },
        { TerminalEmission.WrappedToArrayBuffered, EmissionRequirement.None },
        { TerminalEmission.WrappedCall, EmissionRequirement.None },
        { TerminalEmission.SkipTakeCount, EmissionRequirement.IntResult },
        { TerminalEmission.SkipTakeAny, EmissionRequirement.BoolResult },
        { TerminalEmission.SkipTakeFirst, EmissionRequirement.LastElementResult },
        { TerminalEmission.SkipTakeFirstOrDefault, EmissionRequirement.NullableLastElementResult },
        {
            TerminalEmission.SkipTakeElementAt,
            EmissionRequirement.IndexArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.SkipTakeElementAtOrDefault,
            EmissionRequirement.IndexArgument | EmissionRequirement.NullableLastElementResult
        },
        { TerminalEmission.SkipTakeLast, EmissionRequirement.LastElementResult },
        { TerminalEmission.SkipTakeLastOrDefault, EmissionRequirement.NullableLastElementResult },
        { TerminalEmission.IteratorSelectAny, EmissionRequirement.BoolResult },
        { TerminalEmission.IteratorSelectFirst, EmissionRequirement.LastElementResult },
        { TerminalEmission.IteratorSelectFirstOrDefault, EmissionRequirement.NullableLastElementResult },
        {
            TerminalEmission.IteratorSelectElementAt,
            EmissionRequirement.IndexArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.IteratorSelectElementAtOrDefault,
            EmissionRequirement.IndexArgument | EmissionRequirement.NullableLastElementResult
        },
        { TerminalEmission.IteratorSelectLast, EmissionRequirement.LastElementResult },
        { TerminalEmission.IteratorSelectLastOrDefault, EmissionRequirement.NullableLastElementResult },
        { TerminalEmission.GrownToList, EmissionRequirement.None },
        { TerminalEmission.RootCount, EmissionRequirement.IntResult },
        { TerminalEmission.MappedCount, EmissionRequirement.IntResult },
        { TerminalEmission.RepeatToList, EmissionRequirement.None },
        { TerminalEmission.RootSingle, EmissionRequirement.LastElementResult },
        { TerminalEmission.RootSingleOrDefault, EmissionRequirement.NullableLastElementResult },
        {
            TerminalEmission.RootLastMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.RootLastOrDefaultMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.NullableLastElementResult
        },
        { TerminalEmission.RangeContains, EmissionRequirement.ValueArgument | EmissionRequirement.BoolResult },
        { TerminalEmission.RepeatContains, EmissionRequirement.ValueArgument | EmissionRequirement.BoolResult },
        { TerminalEmission.RangeToArray, EmissionRequirement.None },
        { TerminalEmission.RangeToList, EmissionRequirement.None },
        { TerminalEmission.RepeatToArray, EmissionRequirement.None },
        { TerminalEmission.RootMin, EmissionRequirement.IntResult | EmissionRequirement.IntLastElement },
        { TerminalEmission.RootMax, EmissionRequirement.IntResult | EmissionRequirement.IntLastElement },
        {
            TerminalEmission.ListedElementAt,
            EmissionRequirement.IndexArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.ListedLastMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.LastElementResult
        },
        {
            TerminalEmission.ListedLastOrDefaultMatch,
            EmissionRequirement.PredicateArgument | EmissionRequirement.NullableLastElementResult
        },
        {
            TerminalEmission.FusedReduce,
            EmissionRequirement.FormArguments | EmissionRequirement.ClosedOverWindow
        },
        { TerminalEmission.FusedToHashSet, EmissionRequirement.None },
        {
            TerminalEmission.FusedSequenceEqual,
            EmissionRequirement.FormArguments | EmissionRequirement.BoolResult
        },
        {
            TerminalEmission.FusedToDictionary,
            EmissionRequirement.FormArguments | EmissionRequirement.SteppedSelects
        },
    };

    private static readonly (EmissionRequirement Flag, Func<ChainPlan, bool> Test)[] Tests =
    [
        (EmissionRequirement.PredicateArgument, plan => TerminalForms.Applied(plan.Terminal).Count() == 1),
        (EmissionRequirement.IntResult, plan => IsInt(plan.Terminal.ResultType)),
        (EmissionRequirement.BoolResult, plan => IsBool(plan.Terminal.ResultType)),
        (EmissionRequirement.IntLastElement, plan => IsInt(LastElement(plan))),
        (EmissionRequirement.LastElementResult, plan => plan.Terminal.ResultType == LastElement(plan)),
        (EmissionRequirement.NullableLastElementResult, plan => IsLastOrNullable(plan.Terminal.ResultType, plan)),
        (EmissionRequirement.IndexArgument, plan => IsIndex(plan.Terminal.Arguments)),
        (EmissionRequirement.ValueArgument, plan => IsValue(plan.Terminal.Arguments, LastElement(plan))),
        (EmissionRequirement.FormArguments, HasFormArguments),
        // Behind a Select at a generic site an open accumulator is stepped: over delegate links only.
        (EmissionRequirement.ClosedOverWindow, plan => !GenericLayout.ThroughInterface(plan)
            || AccumulatorTypes.AreClosed(plan)
            || SteppedForm.Plain(plan)
            || (RootTraits.Generated(plan.Root) && Enumerable.Range(0, plan.Stages.Length).All(stage =>
                RootTraits.Narrows(plan, stage) || (plan.Stages[stage].ArgumentKind != ArgumentKind.Count
                    && !OperatorTraits.Indexed(plan.Stages[stage].Operator))))),
        // A key at a generic site behind a Select is a type no interface names: only a stepped carrier hands it on.
        (EmissionRequirement.SteppedSelects, plan =>
            !GenericLayout.ThroughInterface(plan) || SteppedForm.Delegates(plan)),
    ];

    public static EmissionRequirement? Of(TerminalEmission emission) =>
        Rows.TryGetValue(emission, out var flags) ? flags : null;

    internal static bool Met(TerminalEmission emission, ChainPlan plan) =>
        Of(emission) is { } flags && Tests.All(pair => !flags.HasFlag(pair.Flag) || pair.Test(plan));

    private static bool HasFormArguments(ChainPlan plan) =>
        plan.Terminal.Arguments.Length - (TerminalForms.Trailing(plan.Terminal) is null ? 0 : 1)
            == TerminalForms.Declared(plan.Terminal);

    private static string LastElement(ChainPlan plan) =>
        plan.Terminal.SourceElement
        ?? (plan.Stages.Length == 0 ? plan.ElementType : plan.Stages[^1].ResultElementType);

    private static bool IsLastOrNullable(string result, ChainPlan plan) =>
        result == LastElement(plan) || result == LastElement(plan) + "?";

    private static bool IsIndex(EquatableArray<TerminalArgument> arguments) =>
        arguments.Length == 1
        && (IsInt(arguments[0].TypeText) || TerminalForms.IsIndexValue(arguments[0].TypeText));

    private static bool IsValue(EquatableArray<TerminalArgument> arguments, string last) =>
        arguments.Length == 1 && TypeText.RunTimeType(arguments[0].TypeText) == TypeText.RunTimeType(last);

    private static bool IsBool(string type) => type is "bool" or "global::System.Boolean";

    private static bool IsInt(string type) => type is "int" or "global::System.Int32";
}

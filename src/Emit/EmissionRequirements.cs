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
    };

    private static readonly (EmissionRequirement Flag, Func<ChainPlan, bool> Test)[] Tests =
    [
        (EmissionRequirement.PredicateArgument, plan => plan.Terminal.Arguments.Length == 1),
        (EmissionRequirement.IntResult, plan => IsInt(plan.Terminal.ResultType)),
        (EmissionRequirement.BoolResult, plan => IsBool(plan.Terminal.ResultType)),
        (EmissionRequirement.IntLastElement, plan => IsInt(LastElement(plan))),
        (EmissionRequirement.LastElementResult, plan => plan.Terminal.ResultType == LastElement(plan)),
        (EmissionRequirement.NullableLastElementResult, plan => IsLastOrNullable(plan.Terminal.ResultType, plan)),
    ];

    public static EmissionRequirement? Of(TerminalEmission emission) =>
        Rows.TryGetValue(emission, out var flags) ? flags : null;

    internal static bool Met(TerminalEmission emission, ChainPlan plan) =>
        Of(emission) is { } flags && Tests.All(pair => !flags.HasFlag(pair.Flag) || pair.Test(plan));

    private static string LastElement(ChainPlan plan) =>
        plan.Stages.Length == 0 ? plan.ElementType : plan.Stages[^1].ResultElementType;

    private static bool IsLastOrNullable(string result, ChainPlan plan) =>
        result == LastElement(plan) || result == LastElement(plan) + "?";

    private static bool IsBool(string type) => type is "bool" or "global::System.Boolean";

    private static bool IsInt(string type) => type is "int" or "global::System.Int32";
}

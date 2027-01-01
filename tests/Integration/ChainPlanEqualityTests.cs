using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainPlanEqualityTests
{
    private static ChainPlan Build(string elementType = "int", string where = "global::System.Func<int, bool>")
    {
        var whereAt = new Location(1, "data-where", "Program.cs(5,10)");
        var selectAt = new Location(1, "data-select", "Program.cs(5,30)");
        var countAt = new Location(1, "data-count", "Program.cs(5,50)");
        return new ChainPlan(
            RootKind.Array,
            elementType,
            [
                new Stage(OperatorKind.Where, ArgumentKind.Delegate, where, elementType, whereAt),
                new Stage(OperatorKind.Select, ArgumentKind.Delegate, IntToString, "string", selectAt),
            ],
            new Terminal(
                TerminalKind.CountPredicate,
                "int",
                countAt,
                [new TerminalArgument("predicate", "global::System.Func<int, bool>")]),
            [new TypeParameter("T")]);
    }

    [Fact]
    public void PlansBuiltFromEqualValuesAreEqual()
    {
        var first = Build();
        var second = Build();

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    public static TheoryData<string> VariedFields => new(
    [
        "Root",
        "ElementType",
        "Collection",
        "Opening",
        "Stage.Operator",
        "Stage.ArgumentKind",
        "Stage.ArgumentType",
        "Stage.ResultElementType",
        "Stage.Location.Version",
        "Stage.Location.Data",
        "Stage.Location.Display",
        "Stage.Location.Kind",
        "Stage.OperandShape",
        "Stage.OperandRoot",
        "Stage.ParamName",
        "Stage.SourceName",
        "Stage.TypeArguments",
        "Stage.Rest",
        "Stage.Quiet",
        "Stage.Width",
        "Stage.SortKey",
        "Stage.SignedKey",
        "Stage.Origin",
        "Stage.Upcast",
        "Stage.ErasedKey",
        "Stage.OverArray",
        "Stage.OperandLocation",
        "Stage.Consumed",
        "Stage.Viewed",
        "Language",
        "Terminal.Kind",
        "Terminal.ResultType",
        "Terminal.Location.Version",
        "Terminal.Location.Data",
        "Terminal.Location.Display",
        "Terminal.Location.Kind",
        "Terminal.Arguments.Count",
        "Terminal.SourceElement",
        "Terminal.LinqMajor",
        "Terminal.Viewed",
        "Terminal.Argument.Name",
        "Terminal.Argument.TypeText",
        "TypeParameters.Count",
        "TypeParameter.Name",
        "Optimized",
        "TypeParameter.Carried",
        "RootLocation",
        "ThroughSequence",
        "Unwritten",
        "Core",
        "Derived",
        "Marker",
    ]);

    private static ChainPlan Vary(ChainPlan plan, string field) =>
        Variations.TryGetValue(field, out var vary) ? vary(plan) : throw new ArgumentOutOfRangeException(nameof(field));

    private static Dictionary<string, Func<ChainPlan, ChainPlan>> Variations =>
        new[] { PlanVariations, StageVariations, LocationVariations, TerminalVariations, ArgumentVariations }
            .SelectMany(group => group)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

    private static Dictionary<string, Func<ChainPlan, ChainPlan>> PlanVariations => new()
    {
        ["Root"] = plan => plan with { Root = RootKind.List },
        ["RootLocation"] = plan => plan with { RootLocation = plan.Terminal.Location },
        ["ElementType"] = plan => plan with { ElementType = "long" },
        ["Optimized"] = plan => plan with { Optimized = false },
        ["ThroughSequence"] = plan => plan with { ThroughSequence = true },
        ["Unwritten"] = plan => plan with { Unwritten = "TUnnamed" },
        ["Core"] = plan => plan with { Core = true },
        ["Derived"] = plan => plan with { Derived = true },
        ["Marker"] = plan => plan with { Marker = "other" },
        ["Language"] = plan => plan with { Language = plan.Language == default ? (LanguageForm)1 : default },
        ["Collection"] = plan => plan with
        {
            Collection = new CollectionRoot("Own<{0}>", string.Empty, CollectionWalk.Enumerator, "Count", true, true),
        },
        ["Opening"] = plan => plan with { Opening = new SourceCall("Cast", plan.Terminal.Location, "int", false) },
        ["TypeParameters.Count"] = plan => plan with { TypeParameters = [plan.TypeParameters[0], new("U")] },
        ["TypeParameter.Name"] = plan => plan with { TypeParameters = [plan.TypeParameters[0] with { Name = "U" }] },
        ["TypeParameter.Carried"] = plan =>
            plan with { TypeParameters = [plan.TypeParameters[0] with { Carried = true }] },
    };

    private static Dictionary<string, Func<ChainPlan, ChainPlan>> StageVariations => new()
    {
        ["Stage.Operator"] = plan => WithStage(plan, stage => stage with { Operator = OperatorKind.Select }),
        ["Stage.ArgumentKind"] = plan => WithStage(plan, stage => stage with { ArgumentKind = ArgumentKind.Count }),
        ["Stage.ArgumentType"] = plan => WithStage(plan, s => s with { ArgumentType = IntToInt }),
        ["Stage.ResultElementType"] = plan => WithStage(plan, stage => stage with { ResultElementType = "long" }),
        ["Stage.OperandRoot"] = plan => WithStage(plan, stage => stage with { OperandRoot = RootKind.List }),
        ["Stage.ParamName"] = plan => WithStage(plan, stage => stage with { ParamName = "other" }),
        ["Stage.Quiet"] = plan => WithStage(plan, stage => stage with { Quiet = true }),
        ["Stage.Width"] = plan => WithStage(plan, stage => stage with { Width = QuietWidth.Bits8 }),
        ["Stage.SortKey"] = plan => WithStage(plan, stage => stage with { SortKey = SortKey.Signed }),
        ["Stage.SignedKey"] = plan => WithStage(plan, stage => stage with { SignedKey = true }),
        ["Stage.Origin"] = plan => WithStage(plan, stage => stage with { Origin = OperatorKind.TakeLast }),
        ["Stage.Upcast"] = plan => WithStage(plan, stage => stage with { Upcast = true }),
        ["Stage.ErasedKey"] = plan => WithStage(plan, stage => stage with { ErasedKey = true }),
        ["Stage.OverArray"] = plan => WithStage(plan, stage => stage with { OverArray = true }),
        ["Stage.SourceName"] = plan => WithStage(plan, stage => stage with { SourceName = "other" }),
        ["Stage.TypeArguments"] = plan => WithStage(plan, stage => stage with { TypeArguments = ["long"] }),
        ["Stage.Rest"] = plan => WithStage(
            plan, stage => stage with { Rest = [new StageArgument(ArgumentKind.Comparer, "object", "comparer")] }),
        ["Stage.OperandLocation"] = plan => WithStage(plan, s => s with { OperandLocation = s.Location }),
        ["Stage.Consumed"] = plan => WithStage(plan, stage => stage with { Consumed = "object" }),
        ["Stage.Viewed"] = plan => WithStage(plan, stage => stage with { Viewed = true }),
        ["Stage.OperandShape"] = plan => WithStage(plan, s => s with { OperandShape = OperandShape.Text }),
    };

    private static Dictionary<string, Func<ChainPlan, ChainPlan>> LocationVariations => new()
    {
        ["Stage.Location.Version"] = plan => WithStage(plan, s => s with { Location = Newer(s.Location) }),
        ["Stage.Location.Data"] = plan => WithStage(plan, s => s with { Location = Other(s.Location) }),
        ["Stage.Location.Display"] = plan => WithStage(plan, s => s with { Location = Moved(s.Location) }),
        ["Stage.Location.Kind"] = plan => WithStage(plan, s => s with { Location = Clause(s.Location) }),
        ["Terminal.Location.Version"] = plan => WithTerminal(plan, t => t with { Location = Newer(t.Location) }),
        ["Terminal.Location.Data"] = plan => WithTerminal(plan, t => t with { Location = Other(t.Location) }),
        ["Terminal.Location.Display"] = plan => WithTerminal(plan, t => t with { Location = Moved(t.Location) }),
        ["Terminal.Location.Kind"] = plan => WithTerminal(plan, t => t with { Location = Clause(t.Location) }),
    };

    private static Dictionary<string, Func<ChainPlan, ChainPlan>> TerminalVariations => new()
    {
        ["Terminal.Kind"] = plan => WithTerminal(plan, terminal => terminal with { Kind = TerminalKind.Sum }),
        ["Terminal.ResultType"] = plan => WithTerminal(plan, terminal => terminal with { ResultType = "long" }),
        ["Terminal.Arguments.Count"] = plan => WithTerminal(plan, terminal => terminal with { Arguments = [] }),
        ["Terminal.SourceElement"] = plan => WithTerminal(plan, terminal => terminal with { SourceElement = "long" }),
        ["Terminal.LinqMajor"] = plan => WithTerminal(plan, terminal => terminal with { LinqMajor = 11 }),
        ["Terminal.Viewed"] = plan => WithTerminal(plan, terminal => terminal with { Viewed = true }),
    };

    private static Dictionary<string, Func<ChainPlan, ChainPlan>> ArgumentVariations => new()
    {
        ["Terminal.Argument.Name"] = plan => WithArgument(plan, argument => argument with { Name = "other" }),
        ["Terminal.Argument.TypeText"] = plan => WithArgument(plan, argument => argument with { TypeText = "long" }),
    };

    private const string IntToInt = "global::System.Func<int, int>";

    private const string IntToString = "global::System.Func<int, string>";

    private static Location Newer(Location location) => location with { Version = 2 };

    private static Location Other(Location location) => location with { Data = "other" };

    private static Location Moved(Location location) => location with { Display = "Other.cs(1,1)" };

    private static Location Clause(Location location) => location with { Kind = SiteKind.QueryClause };

    private static ChainPlan WithStage(ChainPlan plan, Func<Stage, Stage> change) =>
        plan with { Stages = [change(plan.Stages[0]), plan.Stages[1]] };

    private static ChainPlan WithTerminal(ChainPlan plan, Func<Terminal, Terminal> change) =>
        plan with { Terminal = change(plan.Terminal) };

    private static ChainPlan WithArgument(ChainPlan plan, Func<TerminalArgument, TerminalArgument> change) =>
        WithTerminal(plan, terminal => terminal with { Arguments = [change(terminal.Arguments[0])] });

    [Theory]
    [MemberData(nameof(VariedFields))]
    public void PlansDifferWhenAnyOneValueDiffers(string field)
    {
        var varied = Vary(Build(), field);

        Assert.NotEqual(Build(), varied);
        Assert.False(Build() == varied);
        Assert.True(Build() != varied);
    }

    [Theory]
    [InlineData(
        typeof(ChainPlan),
        "Root,ElementType,Stages,Terminal,TypeParameters,Collection,Opening,RootLocation,Optimized,Language,"
        + "ThroughSequence,Derived,Unwritten,Core,Marker")]
    [InlineData(
        typeof(Stage),
        "Operator,ArgumentKind,ArgumentType,ResultElementType,Location,OperandRoot,Consumed,Viewed,OperandLocation,"
        + "OperandShape,ParamName,SourceName,TypeArguments,Rest,Quiet,Width,SortKey,SignedKey,Origin,"
        + "Upcast,ErasedKey,OverArray")]
    [InlineData(typeof(Terminal), "Kind,ResultType,Location,Arguments,SourceElement,LinqMajor,Viewed")]
    [InlineData(typeof(TerminalArgument), "Name,TypeText")]
    [InlineData(typeof(Location), "Version,Data,Display,Kind")]
    [InlineData(typeof(TypeParameter), "Name,Carried")]
    public void PlanTypesHaveExactlyTheFieldsTheVariationsCover(Type type, string fields)
    {
        // A computed property is no field of the plan.
        var actual = type.GetProperties().Where(p => p.CanWrite).Select(p => p.Name);

        Assert.Equal(fields.Split(','), actual);
    }

    [Fact]
    public void PlansDifferWhenStagesDifferInOrderOrCount()
    {
        var plan = Build();
        var reversed = plan with { Stages = [plan.Stages[1], plan.Stages[0]] };
        var shorter = plan with { Stages = [plan.Stages[0]] };

        Assert.NotEqual(plan, reversed);
        Assert.NotEqual(plan, shorter);
    }

    [Fact]
    public void DefaultAndEmptyArraysAreEqual()
    {
        Assert.Equal(default, EquatableArray.Create<int>([]));
    }
}

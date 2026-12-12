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
                new Stage(OperatorKind.Where, where, elementType, whereAt),
                new Stage(OperatorKind.Select, "global::System.Func<int, string>", "string", selectAt),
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
        "Stage.Operator",
        "Stage.ArgumentType",
        "Stage.ResultElementType",
        "Stage.Location.Version",
        "Stage.Location.Data",
        "Stage.Location.Display",
        "Terminal.Kind",
        "Terminal.ResultType",
        "Terminal.Location.Version",
        "Terminal.Location.Data",
        "Terminal.Location.Display",
        "Terminal.Arguments.Count",
        "Terminal.Argument.Name",
        "Terminal.Argument.TypeText",
        "TypeParameters.Count",
        "TypeParameter.Name",
    ]);

    private static ChainPlan Vary(ChainPlan plan, string field)
    {
        var stage = plan.Stages[0];
        var terminal = plan.Terminal;
        var parameter = plan.TypeParameters[0];
        return field switch
        {
            "Root" => plan with { Root = RootKind.List },
            "ElementType" => plan with { ElementType = "long" },
            "Stage.Operator" => WithStage(plan, stage with { Operator = OperatorKind.Select }),
            "Stage.ArgumentType" => WithStage(plan, stage with { ArgumentType = "global::System.Func<int, int>" }),
            "Stage.ResultElementType" => WithStage(plan, stage with { ResultElementType = "long" }),
            "Stage.Location.Version" => WithStage(plan, stage with { Location = stage.Location with { Version = 2 } }),
            "Stage.Location.Data" => WithStage(plan, stage with { Location = stage.Location with { Data = "other" } }),
            "Stage.Location.Display" => WithStage(plan, stage with { Location = stage.Location with { Display = "Other.cs(1,1)" } }),
            "Terminal.Kind" => plan with { Terminal = terminal with { Kind = TerminalKind.Sum } },
            "Terminal.ResultType" => plan with { Terminal = terminal with { ResultType = "long" } },
            "Terminal.Location.Version" => plan with { Terminal = terminal with { Location = terminal.Location with { Version = 2 } } },
            "Terminal.Location.Data" => plan with { Terminal = terminal with { Location = terminal.Location with { Data = "other" } } },
            "Terminal.Location.Display" => plan with { Terminal = terminal with { Location = terminal.Location with { Display = "Other.cs(1,1)" } } },
            "Terminal.Arguments.Count" => plan with { Terminal = terminal with { Arguments = [] } },
            "Terminal.Argument.Name" => plan with
            {
                Terminal = terminal with { Arguments = [terminal.Arguments[0] with { Name = "other" }] },
            },
            "Terminal.Argument.TypeText" => plan with
            {
                Terminal = terminal with { Arguments = [terminal.Arguments[0] with { TypeText = "long" }] },
            },
            "TypeParameters.Count" => plan with { TypeParameters = [parameter, new TypeParameter("U")] },
            "TypeParameter.Name" => plan with { TypeParameters = [parameter with { Name = "U" }] },
            _ => throw new ArgumentOutOfRangeException(nameof(field)),
        };
    }

    private static ChainPlan WithStage(ChainPlan plan, Stage stage) => plan with { Stages = [stage, plan.Stages[1]] };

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
    [InlineData(typeof(ChainPlan), "Root,ElementType,Stages,Terminal,TypeParameters")]
    [InlineData(typeof(Stage), "Operator,ArgumentType,ResultElementType,Location")]
    [InlineData(typeof(Terminal), "Kind,ResultType,Location,Arguments")]
    [InlineData(typeof(TerminalArgument), "Name,TypeText")]
    [InlineData(typeof(Location), "Version,Data,Display")]
    [InlineData(typeof(TypeParameter), "Name")]
    public void PlanTypesHaveExactlyTheFieldsTheVariationsCover(Type type, string fields)
    {
        var actual = type.GetProperties().Where(p => p.Name != "EqualityContract").Select(p => p.Name);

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

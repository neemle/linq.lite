using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NotBetterListTests
{
    private const string Head = "| scenario | platform | off | on | verdict |\n|---|---|---|---|---|\n";

    [Fact]
    public void BytesListWorseThenEqualThenZeroAndMarkRefusedShapes()
    {
        ShapePair[] pairs =
        [
            new("zero", "JIT x86-64", 0, 0, 1),
            new("zero", "NativeAOT x86-64", 56, 0, 1),
            new("refused-same", "JIT x86-64", 48, 48, 1),
            new("up", "JIT x86-64", 40, 41, 1),
            new("down", "JIT x86-64", 40, 39, 1),
        ];

        var text = NotBetter.Bytes("10.0.x", pairs);

        Assert.StartsWith(
            "\n#### Not strictly better: 10.0.x, bytes per call\n\n", text, StringComparison.Ordinal);
        Assert.Contains("This list fails no run.\n", text, StringComparison.Ordinal);
        Assert.EndsWith(
            "\n\nListed: 3 of 4 shapes. Rows: 1 worse; 1 equal; 1 equal at 0 B, best possible. "
            + "Refused shapes among them: 1.\n\n" + Head
            + "| up | JIT x86-64 | 40 | 41 | worse |\n"
            + "| refused-same | JIT x86-64 | 48 | 48 | equal, refused |\n"
            + "| zero | JIT x86-64 | 0 | 0 | equal at 0 B, best possible |\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    public void InstructionsNeedOneInstructionPerCallFewerToLeaveTheList()
    {
        ShapePair[] pairs =
        [
            new("one-fewer", "JIT", 1000, 900, 100),
            new("less-than-one", "JIT", 1000, 901, 100),
            new("barely-more", "JIT", 1000, 1001, 100),
            new("none", "JIT", 0, 0, 100),
        ];

        var text = NotBetter.Instructions("10.0.x", pairs);

        Assert.StartsWith(
            "\n#### Not strictly better: 10.0.x, instructions per call\n\n", text, StringComparison.Ordinal);
        Assert.EndsWith(
            "Listed: 3 of 4 shapes. Rows: 1 worse; 2 equal. Refused shapes among them: 0.\n\n" + Head
            + "| barely-more | JIT | 10.0 | 10.0 | worse |\n"
            + "| less-than-one | JIT | 10.0 | 9.0 | equal |\n"
            + "| none | JIT | 0.0 | 0.0 | equal |\n",
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WithEveryShapeStrictlyBetterTheListSaysSoAndHasNoTable()
    {
        var text = NotBetter.Bytes("10.0.x", [new("down", "JIT", 8, 0, 1)]);

        Assert.EndsWith("This list fails no run.\n\nListed: 0 of 1 shapes.\n", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("X64", "JIT x86-64")]
    [InlineData("ARM64", "JIT ARM64")]
    [InlineData("x86-64", "JIT x86-64")]
    [InlineData(null, "JIT")]
    [InlineData("", "JIT")]
    public void ThePlatformNamesTheArchitectureWhereItIsKnown(string? architecture, string platform)
    {
        Assert.Equal(platform, NotBetter.Platform("JIT", architecture));
    }

    [Fact]
    public void TheCompactInstructionGateListsAnEqualShapeAndStillPasses()
    {
        using var output = new StringWriter { NewLine = "\n" };
        var tool = new ToolContext(output, name => name == "RUNNER_ARCH" ? "ARM64" : null);
        ScenarioMeasure[] rows =
        [
            new("same", "zero", [new("off-aot", 0, 1000), new("on-aot", 0, 1000)]),
            new("fewer", "zero", [new("off-aot", 0, 1000), new("on-aot", 0, 500)]),
        ];

        var code = InstrCompactCommand.Gate("10.0.x", rows, 100, tool);

        Assert.Equal(0, code);
        Assert.EndsWith(
            "Listed: 1 of 2 shapes. Rows: 1 equal. Refused shapes among them: 0.\n\n" + Head
            + "| same | NativeAOT ARM64 | 10.0 | 10.0 | equal |\n",
            output.ToString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheInstructionGateListsBothRuntimesOfItsArchitectureAndPassesAsBefore()
    {
        var names = InstrManifests.RealNames();
        var folder = Directory.CreateTempSubdirectory("not-better").FullName;
        var equal = names.First(name => !JitInformational.Contains(name));
        var rows = names.Select(name => name == equal
            ? InstrManifests.Row(name, offAot: 50, onAot: 50)
            : InstrManifests.Row(name, offAot: 500, onAot: 25)).ToList();
        ManifestFiles.Write(folder, InstrManifests.Leg(names, 0, 1) with { Scenarios = rows });
        using var output = new StringWriter { NewLine = "\n" };
        var tool = new ToolContext(
            output, name => name == "NEEDS" ? """{"instr-leg":{"result":"success"}}""" : null);

        var code = new InstrGateCommand(tool).Run(["10.0.x", folder, "ARM64"]);

        Assert.Equal(0, code);
        var text = output.ToString();
        Assert.Contains("#### Not strictly better: 10.0.x, instructions per call\n", text, StringComparison.Ordinal);
        Assert.Contains(
            Head + $"| {equal} | NativeAOT ARM64 | 0.5 | 0.5 | equal |\n", text, StringComparison.Ordinal);
    }
}

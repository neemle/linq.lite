using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ArgumentCheckTests
{
    public static TheoryData<string> Cases
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var check in ArgumentCheckCase.All())
            {
                data.Add(check.ToString());
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryInterceptorThrowsWhatSystemLinqThrowsAtTheSameMoment(string name)
    {
        var check = ArgumentCheckCase.All().Single(c => c.ToString() == name);

        AssertSameAsSystemLinq(check);
    }

    private static void AssertSameAsSystemLinq(ArgumentCheckCase check)
    {
        var source = ArgumentCheckPrograms.Source(check);
        var classic = Harness.Classic(source);
        var run = Harness.Report(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Equal(2 * (check.Links + 1), Parity.InterceptorCount(run.Result));
        Parity.AssertSame(classic, run.Result);
        AssertExpectedOutput(check, run.Result.Output);
        var chains = ReportReader.Chains(run.Report);
        Assert.Equal(2, chains.Length);
        Assert.All(chains, chain => Assert.Equal(ReportDescriptors.InterceptedId, chain.Id));
    }

    public static TheoryData<string> GenericCases
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var check in ArgumentCheckCase.AllGeneric())
            {
                data.Add(check.ToString());
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(GenericCases))]
    public void EveryGenericInterceptorThrowsWhatSystemLinqThrowsAtTheSameMoment(string name)
    {
        var check = ArgumentCheckCase.AllGeneric().Single(c => c.ToString() == name);

        AssertSameAsSystemLinq(check);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANullPredicateStopsTheChainBeforeTheSelectorArgumentIsEvaluated(bool overList)
    {
        var run = Parity.Intercepted(Program(overList,
            "a.Where((Func<int, bool>)null!).Select(T.A(\"selector\", x => T.F(x))).Count()"));

        Assert.Equal(
            Lines("ANE System.ArgumentNullException predicate Value cannot be null. (Parameter 'predicate')"),
            run.Output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANullSelectorBehindAPredicateStopsAfterTheArgumentsOfTheEarlierLinks(bool overList)
    {
        var run = Parity.Intercepted(Program(overList,
            "a.Where(T.A(\"predicate\", x => T.P(x))).Select((Func<int, int>)null!).Count()"));

        Assert.Equal(
            Lines("arg predicate",
                "ANE System.ArgumentNullException selector Value cannot be null. (Parameter 'selector')"),
            run.Output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANullRootWithANullPredicateNamesTheSourceFirst(bool overList)
    {
        var run = Parity.Intercepted(Program(overList, "none.Where((Func<int, bool>)null!).Count()"));

        Assert.Equal(
            Lines("ANE System.ArgumentNullException source Value cannot be null. (Parameter 'source')"),
            run.Output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANullRootStillEvaluatesTheArgumentOfTheFirstLinkBeforeTheThrow(bool overList)
    {
        var run = Parity.Intercepted(Program(overList,
            "none.Where(T.A(\"predicate\", x => T.P(x))).Select(T.A(\"selector\", x => T.F(x))).Sum()"));

        Assert.Equal(
            Lines("arg predicate",
                "ANE System.ArgumentNullException source Value cannot be null. (Parameter 'source')"),
            run.Output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARepeatedThrowAtALaterLinkLeavesEveryNextChainWorking(bool overList)
    {
        var source = Program(overList, "a.Where(T.A(\"predicate\", x => T.P(x))).Select((Func<int, int>)null!).Count()",
            repeat: 3);
        var run = Parity.Intercepted(source);

        Assert.Equal(3, run.Output.Split("ANE ").Length - 1);
        Assert.Contains("again", run.Output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThrowAtALaterLinkReturnsTheCarrierToTheFreeSlotWithNoReferenceKept(bool overList)
    {
        var result = Harness.Run(CarrierProbe(overList, "a.Where(x => T.P(x)).Select((Func<int, int>)null!).Count()"));

        Assert.Null(result.Failure);
        Assert.Equal(Lines("ANE", "slot True", "_select1 True", "_source True", "_where0 True"), result.Output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThrowAtTheFirstLinkNeverTakesTheCarrierFromTheFreeSlot(bool overList)
    {
        var result = Harness.Run(CarrierProbe(overList, "a.Where((Func<int, bool>)null!).Select(x => T.F(x)).Count()"));

        Assert.Null(result.Failure);
        Assert.Equal(Lines("ANE", "slot False"), result.Output);
    }

    private static void AssertExpectedOutput(ArgumentCheckCase check, string output)
    {
        var lines = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var thrown = Array.FindIndex(lines, line => line.StartsWith("ANE ", StringComparison.Ordinal));
        var again = Array.IndexOf(lines, "again");
        var arguments = Enumerable.Range(0, check.ArgumentsBeforeTheThrow).Select(link => "arg " + link);

        Assert.Equal(arguments, lines[..thrown]);
        Assert.Equal(
            "ANE System.ArgumentNullException " + check.ExpectedParamName + " Value cannot be null. (Parameter '"
                + check.ExpectedParamName + "')",
            lines[thrown]);
        Assert.Equal(thrown + 1, again);
        var later = lines[(again + 1)..].TakeWhile(line => line.StartsWith("arg ", StringComparison.Ordinal));
        Assert.Equal(Enumerable.Range(0, check.Arguments).Select(link => "arg " + link), later);
        Assert.True(lines.Length > again + 1 + check.Arguments);
    }

    private static string Program(bool overList, string chain, int repeat = 1) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n" + Declaration(overList)
        + (chain.StartsWith("none", StringComparison.Ordinal) ? ArgumentCheckCase.TypeOf(overList) + " none = null!;\n"
            : string.Empty)
        + string.Concat(Enumerable.Repeat("try { Console.WriteLine(" + chain
        + "); }\ncatch (ArgumentNullException e) { Console.WriteLine(\"ANE \" + e.GetType().FullName + \" \" + "
        + "e.ParamName + \" \" + e.Message); }\n", repeat))
        + (repeat > 1
            ? "Console.WriteLine(\"again\");\nConsole.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Count());\n"
                : string.Empty)
        + "\n"
        + ArgumentCheckPrograms.Tracing;

    private static string CarrierProbe(bool overList, string chain) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Reflection;\n\n"
            + Declaration(overList)
        + "try { Console.WriteLine(" + chain + "); }\ncatch (ArgumentNullException) { Console.WriteLine(\"ANE\"); }\n"
        + "var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;\n"
        + "var slots = new List<FieldInfo>();\n"
        + "foreach (var type in typeof(T).Assembly.GetTypes()) foreach (var f in type.GetFields(flags))\n"
        + "    if (f.Name.StartsWith(\"s_free\") && !type.Name.StartsWith(\"Wide\")\n"
        + "        && f.FieldType.Name.EndsWith(\"Carrier\")) slots.Add(f);\n"
        + "if (slots.Count != 1) throw new InvalidOperationException(\"free slots: \" + slots.Count);\n"
        + "var free = slots[0];\n"
        + "var carrier = free.FieldType;\n"
        + "var slot = free.GetValue(null);\n"
        + "Console.WriteLine(\"slot \" + (slot is not null));\n"
        + "if (slot is not null) foreach (var f in carrier.GetFields(BindingFlags.Instance | BindingFlags.Public | "
        + "BindingFlags.NonPublic).OrderBy(f => f.Name)) Console.WriteLine(f.Name + \" \" + (f.GetValue(slot) is "
        + "null));\n\n"
        + ArgumentCheckPrograms.Tracing;

    private static string Declaration(bool overList) =>
        ArgumentCheckCase.TypeOf(overList) + " a = " + ArgumentCheckCase.ValueOf(overList) + ";\n";

    private static string Lines(params string[] lines) =>
        string.Concat(lines.Select(line => line + Environment.NewLine));
}

using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class BareContainsTests
{
    private const string OnlyLinq = """
        using System.Linq;

        int[] array = { 1, 2, 3 };
        int[] none = null!;
        System.Console.WriteLine(array.Contains(2));
        try { System.Console.WriteLine(none.Contains(1)); }
        catch (System.ArgumentNullException e) { System.Console.WriteLine(e.ParamName); }
        System.Console.WriteLine(array.ElementAt(1));
        """;

    private const string WithSystem = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3 };
        var list = new List<int>(array);
        Console.WriteLine(array.Contains(2));
        Console.WriteLine(list.Contains(2));
        Console.WriteLine(array.Where(x => x > 0).Contains(2));
        """;

    [Fact]
    public void AnArrayContainsWithOnlyTheLinqNamespaceImportedIsABareTerminalRefusedAndReported()
    {
        var result = Parity.Untouched(OnlyLinq);
        var report = ReportReader.Chains(Harness.Report(OnlyLinq).Report);

        Assert.Null(result.Failure);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(["True", "source", "2"], lines);
        Assert.Equal(3, report.Length);
        Assert.All(report, entry => Assert.Equal(LinqLite.Generator.ReportDescriptors.RefusedId, entry.Id));
        Assert.Equal(["Contains", "Contains", "ElementAt"], report.Select(entry => entry.Chain).ToArray());
    }

    [Fact]
    public void WhereSystemIsImportedTheBareFormsBindToTheSpanOrTheListAndOnlyTheChainIsAnEnumerableCall()
    {
        var result = Parity.Intercepted(WithSystem);
        var report = ReportReader.Chains(Harness.Report(WithSystem).Report);

        Assert.Null(result.Failure);
        var entry = Assert.Single(report);
        Assert.Equal("Where.Contains", entry.Chain);
        Assert.Equal(LinqLite.Generator.ReportDescriptors.InterceptedId, entry.Id);
    }
}

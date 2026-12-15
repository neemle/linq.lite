using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EscapedNameTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var array = new[] { 1, 2, 3, 4 };
        var list = new List<int>(array);
        Console.WriteLine(array.Where(x => x > 1).@Count());
        Console.WriteLine(array.@Where(x => x > 1).@Select(x => x + 1).@Contains(3));
        Console.WriteLine(list.Where(x => x > 1).@ElementAt(1));
        Console.WriteLine(list.@Select(x => x + 1).@ElementAtOrDefault(9));
        Console.WriteLine(array.@Where(x => x > 1).@Select(x => x * 2).@Sum());
        Console.WriteLine(array.Select(x => x).@Where(x => x > 2).@First());
        """;

    [Fact]
    public void AnEscapedOperatorOrTerminalNameIsInterceptedAndTheReportAgrees()
    {
        var result = Parity.Intercepted(Program);

        Assert.Null(result.Failure);
        Assert.Equal(15, Parity.InterceptorCount(result));
        var report = ReportReader.Chains(Harness.Report(Program).Report);
        Assert.Equal(6, report.Length);
        Assert.All(report, entry => Assert.Equal(LinqLite.Generator.ReportDescriptors.InterceptedId, entry.Id));
    }
}

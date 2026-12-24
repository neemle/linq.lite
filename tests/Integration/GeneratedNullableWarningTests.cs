using Xunit;

namespace LinqLite.Integration.Tests;

// The harness compiles with nullable enabled and warnings as errors, as a strict consumer does.
public sealed class GeneratedNullableWarningTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        string[] sure = { "a", "bb" };
        string?[] maybe = { "a", null, "ccc" };
        List<string?> names = new(maybe);
        List<string> list = new(sure);
        Dictionary<string, List<int?>?>[] maps = { new() { ["k"] = null } };
        Console.WriteLine(names.Where(x => x is not null).Select(x => x!).ToList().Count);
        Console.WriteLine(maybe.Where(x => x is not null).Select(x => x!).ToArray().Length);
        Console.WriteLine(sure.Where<string?>(x => x != null).ToArray().Length);
        Console.WriteLine(sure.Select<string?, string>(x => x ?? "").ToArray().Length);
        Console.WriteLine(list.Where<string?>(x => x != null).Select<string?, string?>(x => x).ToList().Count);
        Console.WriteLine(sure.Where(x => x.Length > 0).ToArray<string?>().Length);
        Console.WriteLine(sure.Where<object?>(x => x != null).ToArray().Length);
        Console.WriteLine(sure.Append<string?>(null).ToArray().Length);
        Console.WriteLine(list.Concat<string?>(maybe).Count());
        Console.WriteLine(maybe!.Where<string>(x => x is not null).ToList().Count);
        Console.WriteLine(maybe!.Select<string, int>(x => x is null ? 0 : x.Length).Sum());
        Console.WriteLine(maps.Where<Dictionary<string, List<int?>?>?>(x => x is not null).ToList().Count);
        Console.WriteLine(maps.Where(x => x.Count > 0).Select(x => x.Values).ToArray().Length);
        """;

    [Fact]
    public void TheConsumerItselfBuildsWithoutAWarning() =>
        Assert.Empty(Harness.Build(Program, generatorsOn: false));

    [Fact]
    public void NoNullableWarningOfGeneratedCodeReachesTheConsumer() =>
        Assert.Empty(Harness.Build(Program, generatorsOn: true));

    [Fact]
    public void TheChainsAnswerAsSystemLinq() => Parity.Intercepted(Program);
}

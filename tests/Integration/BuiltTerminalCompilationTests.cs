using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class BuiltTerminalCompilationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        string[] plain = { "a", "bb", "ccc" };
        var words = new List<string>(plain);
        var numbers = new List<int> { 1, 2, 3 };
        string? none = null;
        IEnumerable<string?> second = new string?[] { "bb", "ccc" };
        Console.WriteLine(numbers.Select(x => x + 1).LastOrDefault(-1));
        Console.WriteLine(numbers.Select(x => x + 1).LastOrDefault(x => x > 9, -1));
        Console.WriteLine(numbers.Select(x => x + 1).FirstOrDefault(-1));
        Console.WriteLine(numbers.Select(x => x + 1).SingleOrDefault(x => x > 3, -1));
        Console.WriteLine(words.Select(x => x + "!").SingleOrDefault(x => x.Length > 9, "none"));
        Console.WriteLine(plain.Where(x => x.Length > 5).LastOrDefault(none) ?? "null");
        Console.WriteLine(plain.Where(x => x.Length > 1).FirstOrDefault(none) ?? "null");
        Console.WriteLine(plain.Where(x => x.Length > 0).FirstOrDefault(x => x!.Length > 5, null) ?? "null");
        Console.WriteLine(words.Select(x => x + "!").SingleOrDefault(x => x!.Length > 9, none) ?? "null");
        Console.WriteLine(plain.Skip(1).Take(2).LastOrDefault(none) ?? "null");
        Console.WriteLine(plain.Where(x => x.Length > 1).SequenceEqual(second));
        Console.WriteLine(plain.Skip(1).Take(2).SequenceEqual(second));
        Console.WriteLine(words.Skip(1).SequenceEqual(second, StringComparer.OrdinalIgnoreCase));
        Console.WriteLine(words.Select(x => x).SequenceEqual(second));
        Console.WriteLine(words.Skip(1).Take(1).SequenceEqual(second));
        var queue = new Queue<int>(numbers);
        var set = new HashSet<int>(numbers);
        Console.WriteLine(queue.Skip(1).Take(2).SequenceEqual(new[] { 2, 3 }));
        Console.WriteLine(queue.Skip(1).SequenceEqual(new List<int> { 2, 3 }, EqualityComparer<int>.Default));
        Console.WriteLine(set.Skip(1).Take(2).SequenceEqual(new HashSet<int> { 2, 3 }));
        Console.WriteLine(set.Select(x => x + 1).ToDictionary(x => x).Count);
        Console.WriteLine(queue.Select(x => x + 1).Take(2).ToDictionary(x => x, x => x).Count);
        Console.WriteLine(queue.Skip(1).Take(2).ToHashSet().Count);
        Console.WriteLine(queue.Select(x => x + 1).ElementAt(^1));
        Console.WriteLine(set.Skip(1).Take(2).ElementAtOrDefault(^1));
        """;

    [Theory]
    [InlineData("enable")]
    [InlineData("disable")]
    public void DefaultValuesNullableSpellingsAndCollectionRootsCompileWithoutADiagnostic(string nullable)
    {
        var mode = "-p:Nullable=" + nullable;
        var annotations = "-p:NoWarn=" + (nullable == "enable" ? string.Empty : "CS8632");

        var classic = ConsumerBuild.Run(Program, mode, annotations, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Program, mode, annotations, "-p:LinqLiteEnabled=true");

        TestContext.Current.TestOutputHelper?.WriteLine(classic.BuildLog + classic.Output);
        Assert.Equal(0, classic.ExitCode);
        TestContext.Current.TestOutputHelper?.WriteLine(generated.BuildLog + generated.Output);
        Assert.Equal(0, generated.ExitCode);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
    }
}

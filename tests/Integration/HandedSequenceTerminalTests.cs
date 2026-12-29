using Xunit;

namespace LinqLite.Integration.Tests;

// A terminal behind a hand-back walks the sequence System.Linq returned, and answers and throws as System.Linq does.
public sealed class HandedSequenceTerminalTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] none = [];
        int[] items = [1, 2, 3, 4];
        var own = new Own { 1, 2, 3, 4 };
        Run(none, items);
        Run(items, items);
        Run(none, own);
        Run(none, none);

        static void Run(IEnumerable<int> first, IEnumerable<int> second)
        {
            var a = first is int[] left ? left : [];
            if (second is int[] b)
            {
                Show(() => a.Concat(b).Skip(1).Count(x => x > 1));
                Show(() => a.Concat(b).Skip(1).Any(x => x > 2));
                Show(() => a.Concat(b).Skip(1).All(x => x > 2));
                Show(() => a.Concat(b).Skip(1).Aggregate((s, x) => s * 10 + x));
                Show(() => a.Concat(b).Skip(1).Aggregate(5, (s, x) => s * 10 + x));
                Show(() => a.Concat(b).Skip(1).Aggregate(5, (s, x) => s * 10 + x, s => -s));
                Show(() => a.Concat(b).Skip(1).Count(x => x > 2 ? throw new InvalidOperationException("boom") : true));
            }
            else
            {
                var held = (Own)second;
                Show(() => a.Concat(held).Count(x => x > 1));
                Show(() => a.Concat(held).Any(x => x > 2));
                Show(() => a.Concat(held).All(x => x > 2));
                Show(() => a.Concat(held).Aggregate((s, x) => s * 10 + x));
                Show(() => a.Concat(held).Aggregate(5, (s, x) => s * 10 + x));
                Show(() => a.Concat(held).Aggregate(5, (s, x) => s * 10 + x, s => -s));
            }
        }

        static void Show<T>(Func<T> read)
        {
            try
            {
                Console.WriteLine(read());
            }
            catch (InvalidOperationException error)
            {
                Console.WriteLine(error.GetType().Name + " " + error.Message.Length);
            }
        }

        sealed class Own : List<int>
        {
        }
        """;

    private const string Reducing = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var own = new Own { 3, 1, 4, 2 };
        var none = new Own();
        List<int> plain = [6, 5];
        Run(own, plain);
        Run(plain, own);
        Run(none, none);
        Words(new Named { "b", "a" }, ["c"]);
        Words(["c"], new Named { "b", "a" });

        static void Run(List<int> first, List<int> second)
        {
            Show(() => first.Concat(second).LongCount(x => x > 1));
            Show(() => first.Concat(second).Sum(x => x * 2));
            Show(() => first.Concat(second).Average(x => x));
            Show(() => first.Concat(second).Min(x => -x));
            Show(() => first.Concat(second).Max(x => -x));
            Show(() => first.Concat(second).MinBy(x => -x));
            Show(() => first.Concat(second).MaxBy(x => -x));
            Show(() => first.Concat(second).Sum(x => x > 3 ? throw new InvalidOperationException("boom") : x));
        }

        static void Words(List<string> first, List<string> second)
        {
            Show(() => first.Concat(second).Min());
            Show(() => first.Concat(second).Max());
        }

        static void Show<T>(Func<T> read)
        {
            try
            {
                Console.WriteLine(read());
            }
            catch (InvalidOperationException error)
            {
                Console.WriteLine(error.GetType().Name);
            }
        }

        sealed class Own : List<int>
        {
        }

        sealed class Named : List<string>
        {
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    public void TheHandedSequenceAnswersAsSystemLinqDoes(string configuration)
    {
        var result = OffAndOn.Run(Program, configuration);

        Assert.NotEmpty(result.GeneratedFiles);
    }

    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    public void AReducingTerminalOverTheHandedSequenceAnswersAsSystemLinqDoes(string configuration)
    {
        var result = OffAndOn.Run(Reducing, configuration);

        Assert.NotEmpty(result.GeneratedFiles);
    }
}

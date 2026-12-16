using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ContainsEqualityTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Items = """
        static class H
        {
            public static void Run<R>(string label, Func<R> go)
            {
                try { Console.WriteLine(label + " = " + go()); }
                catch (Exception e) { Console.WriteLine(label + " ! " + e.GetType().FullName + " " + e.Message); }
            }

            public static Action? Hook { get; set; }
        }

        sealed class Kind(int number) : IEquatable<Kind>
        {
            public int Number => number;

            public bool Equals(Kind? other)
            {
                Console.WriteLine("Kind " + Number + ":" + other?.Number);
                if (Number == 5) throw new InvalidOperationException("receiver " + Number);
                H.Hook?.Invoke();
                return Number == 2;
            }
        }

        sealed class Plain(int number)
        {
            public int Number => number;

            public override bool Equals(object? other)
            {
                Console.WriteLine("Plain " + Number + ":" + (other as Plain)?.Number);
                H.Hook?.Invoke();
                return Number == 2;
            }

            public override int GetHashCode() => Number;
        }

        struct Pair(int number) : IEquatable<Pair>
        {
            public int Number => number;

            public bool Equals(Pair other)
            {
                Console.WriteLine("Pair " + Number + ":" + other.Number);
                return Number == 2;
            }
        }
        """;

    private const string Chains = """
        var kinds = new[] { new Kind(1), new Kind(2), new Kind(3) };
        var plains = new[] { new Plain(1), new Plain(2), new Plain(3) };
        var pairs = new[] { new Pair(1), new Pair(2), new Pair(3) };
        H.Run("kind where", () => kinds.Where(x => true).Contains(new Kind(9)));
        H.Run("kind select", () => kinds.Select(x => x).Contains(new Kind(2)));
        H.Run("kind where-select",
            () => kinds.Where(x => x.Number > 0).Select(x => new Kind(x.Number + 1)).Contains(new Kind(7)));
        H.Run("kind receiver throws",
            () => kinds.Select(x => new Kind(x.Number + 4)).Where(x => true).Contains(new Kind(1)));
        H.Run("kind value throws", () => kinds.Where(x => true).Contains(new Kind(5)));
        H.Run("plain where", () => plains.Where(x => true).Contains(new Plain(9)));
        H.Run("plain select-select", () => plains.Select(x => x).Select(x => x).Contains(new Plain(9)));
        H.Run("pair where", () => pairs.Where(x => true).Contains(new Pair(9)));
        H.Run("pair select", () => pairs.Select(x => x).Select(x => x).Contains(new Pair(3)));
        H.Run("kind list", () => new List<Kind>(kinds).Where(x => true).Contains(new Kind(9)));
        H.Run("plain list select", () => new List<Plain>(plains).Select(x => x).Contains(new Plain(9)));
        H.Run("pair list where-select",
            () => new List<Pair>(pairs).Where(x => true).Select(x => x).Contains(new Pair(9)));
        H.Run("generic kind", () => G.Find(kinds, new Kind(9)));
        H.Run("generic plain", () => G.Find(plains, new Plain(9)));
        H.Run("generic pair", () => G.Find(pairs, new Pair(9)));
        H.Run("generic pair list", () => G.Find(new List<Pair>(pairs), new Pair(9)));

        static class G
        {
            public static bool Find<T>(T[] source, T value) =>
                source.Select(x => x).Where(x => true).Select(x => x).Contains(value);

            public static bool Find<T>(List<T> source, T value) => source.Select(x => x).Select(x => x).Contains(value);
        }
        """;

    private const string Nulls = """
        string?[] words = { "a", null, "b" };
        Box?[] boxes = { new Box(), null, new Box() };
        int?[] numbers = { 1, null, 3 };
        H.Run("string null element", () => words.Where(x => true).Contains(null));
        H.Run("string value", () => words.Select(x => x).Contains("b"));
        H.Run("string absent", () => words.Select(x => x).Where(x => true).Contains("z"));
        H.Run("box null", () => boxes.Where(x => true).Contains(null));
        H.Run("box reference", () => boxes.Where(x => true).Select(x => x).Contains(boxes[2]));
        H.Run("nullable null", () => numbers.Where(x => true).Contains(null));
        H.Run("nullable value", () => numbers.Select(x => x).Contains(3));
        H.Run("nullable list", () => new List<int?>(numbers).Select(x => x).Select(x => x).Contains(null));
        H.Run("string select number", () => words.Where(x => true).Select(x => x?.Length).Contains(1));
        H.Run("type changing", () => words.Select(x => x?.Length ?? 0).Where(x => true).Contains(1));

        sealed class Box
        {
        }
        """;

    private const string Changes = """
        var list = new List<Kind> { new(1), new(3), new(4) };
        H.Hook = () => list.Add(new Kind(8));
        H.Run("list where", () => list.Where(x => true).Contains(new Kind(9)));
        list = new List<Kind> { new(1), new(3), new(4) };
        H.Run("list select", () => list.Select(x => x).Contains(new Kind(9)));
        list = new List<Kind> { new(1), new(3), new(4) };
        H.Run("list where-select", () => list.Where(x => true).Select(x => x).Contains(new Kind(9)));
        list = new List<Kind> { new(1), new(3), new(4) };
        H.Run("list select-where", () => list.Select(x => x).Where(x => true).Contains(new Kind(9)));
        H.Hook = () => list.Clear();
        list = new List<Kind> { new(1), new(3), new(4) };
        H.Run("list select cleared", () => list.Select(x => x).Contains(new Kind(9)));
        list = new List<Kind> { new(1), new(3), new(4) };
        H.Run("list where cleared", () => list.Where(x => true).Contains(new Kind(9)));
        list = new List<Kind> { new(1), new(3), new(4) };
        H.Run("list where-select cleared", () => list.Where(x => true).Select(x => x).Contains(new Kind(9)));
        var array = new[] { new Kind(1), new Kind(3), new Kind(4) };
        H.Hook = () => array[2] = new Kind(2);
        H.Run("array where", () => array.Where(x => true).Contains(new Kind(9)));
        H.Hook = null;
        """;

    [Theory]
    [InlineData(Chains)]
    [InlineData(Nulls)]
    [InlineData(Changes)]
    public void ContainsComparesTheElementWithTheValueAsSystemLinqDoesAndEveryChainIsIntercepted(string body)
    {
        var source = Header + body + "\n" + Items;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.NotEqual(0, Parity.InterceptorCount(result));
        var answers = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Count(line => line.Contains(" = ", StringComparison.Ordinal)
                || line.Contains(" ! ", StringComparison.Ordinal));
        Assert.Equal(body.Split("H.Run(").Length - 1, answers);
    }
}

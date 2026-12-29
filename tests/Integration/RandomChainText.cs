using System.Text;

namespace LinqLite.Integration.Tests;

// The C# of one random chain: the parameter it reads, how that is built, the chain, what it hands back and the
// element types whose other sequences it reads.
internal sealed record RandomChainText(string Parameter, string Build, string Expression, string Result,
    IReadOnlyList<RandomChainType> Seconds)
{
    private static readonly (int Weight, Func<RandomChainScope, string> Value)[] Calls =
        [.. RandomChainFilters.Calls, .. RandomChainSets.Calls, .. RandomChainShapes.Calls];

    public static RandomChainText Of(RandomChain chain)
    {
        var type = chain.Element;
        var seconds = new List<RandomChainType>();
        var expression = new StringBuilder(chain.Source.Root.Replace("{make}", type.Make));
        for (var i = 0; i < chain.Links.Length; i++)
        {
            var scope = new RandomChainScope(chain.Links[i], i, type, chain.Captures);
            expression.Append(Weighted.Pick(Calls, Choice(chain.Links[i]))(scope));
            type = scope.Type;
            seconds.AddRange(scope.Seconds);
        }

        var last = new RandomChainScope(chain.Terminal, 10, type, chain.Captures);
        var (text, result) = Last(chain.Terminal, last);
        expression.Append(text);
        seconds.AddRange(last.Seconds);
        var source = chain.Source;
        var build = chain.NullSource ? "null!" : Typed(source.Build.Replace("{items}", "Mk.Items(codes, {make})"));
        return new RandomChainText(Typed(source.Parameter), build, expression.ToString(), result, seconds);

        string Typed(string written) =>
            written.Replace("{T}", chain.Element.Name).Replace("{make}", chain.Element.Make);
    }

    // The call is drawn apart from its arguments, which would else repeat its first draw.
    private static Random Choice(int seed) => new(seed ^ 0x5bd1e99);

    private static (string Text, string Result) Last(int terminal, RandomChainScope scope) => terminal switch
    {
        RandomChain.PlainArray => (".ToArray()", scope.Type.Name + "[]"),
        RandomChain.PlainCount => (".Count()", "int"),
        _ => Weighted.Pick(RandomChainTerminals.Calls, Choice(terminal))(scope),
    };
}

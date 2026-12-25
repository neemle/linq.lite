using System.Collections;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The same chain on System.Linq, a link at a time, evaluating source and arguments as the consumer's statement does.
internal static class PlanReference
{
    public static object Run(string links, TerminalKind sink, PlanWorld world)
    {
        IEnumerable? sequence = world.Source();
        for (var link = 0; link < links.Length; link++)
        {
            sequence = sequence is IEnumerable<string> texts
                ? Linked(texts, links[link], link, world)
                : Linked((IEnumerable<int>)sequence!, links[link], link, world);
            world.Made(link);
        }

        world.Terminal();
        return sequence is IEnumerable<string> last ? Ended(last, sink) : Ended((IEnumerable<int>)sequence!, sink);
    }

    private static IEnumerable Linked<T>(IEnumerable<T> source, char letter, int link, PlanWorld world)
    {
        var argument = world.Argument(link);
        if (letter == 'W')
        {
            return source.Where((Func<T, bool>)argument!);
        }

        if (typeof(T) == typeof(int))
        {
            return source.Select((Func<T, string>)argument!);
        }

        return source.Select((Func<T, int>)argument!);
    }

    private static object Ended<T>(IEnumerable<T> sequence, TerminalKind sink) => sink switch
    {
        TerminalKind.Count => sequence.Count(),
        TerminalKind.ToArray => sequence.ToArray(),
        _ => throw new NotSupportedException("No reference for the sink " + sink),
    };
}

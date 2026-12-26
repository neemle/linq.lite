using System.Collections;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The same chain on System.Linq, a link at a time, evaluating source and arguments as the consumer's statement does.
internal static class PlanReference
{
    public static object? Run(string links, TerminalKind sink, PlanWorld world)
    {
        IEnumerable? sequence = world.Source();
        var element = typeof(int);
        for (var link = 0; link < links.Length; link++)
        {
            var argument = world.Argument(link);
            var result = links[link] == 'W' ? element : PlanWorld.Mapped(sink, element);
            sequence = sequence switch
            {
                IEnumerable<string> texts => Linked(texts, links[link], argument, result),
                IEnumerable<long?> numbers => Linked(numbers, links[link], argument, result),
                _ => Linked((IEnumerable<int>)sequence!, links[link], argument, result),
            };
            element = result;
            world.Made(link);
        }

        var names = EmitterPlans.Arguments(sink, "int", "long", "string").Select(argument => argument.Name);
        object?[] given = [.. names.Select((name, at) => world.Given(at, name))];
        world.Terminal();
        return sequence switch
        {
            IEnumerable<string> texts => PlanEnds<string>.Rows[sink](texts, given),
            IEnumerable<long?> numbers => PlanEnds<long?>.Rows[sink](numbers, given),
            _ => PlanEnds<int>.Rows[sink]((IEnumerable<int>)sequence!, given),
        };
    }

    private static IEnumerable Linked<T>(IEnumerable<T> source, char letter, Delegate? argument, Type result)
    {
        if (letter == 'W')
        {
            return source.Where((Func<T, bool>)argument!);
        }

        if (result == typeof(string))
        {
            return source.Select((Func<T, string>)argument!);
        }

        return result == typeof(int)
            ? source.Select((Func<T, int>)argument!)
            : source.Select((Func<T, long?>)argument!);
    }
}

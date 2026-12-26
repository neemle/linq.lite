using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The user's side of one run: the source, the lambdas made from the chain as written, and a log of what they do.
internal sealed class PlanWorld
{
    public const int NoSource = -1;

    private readonly string _links;

    private readonly int[] _array;

    private readonly List<int> _list;

    private int _filtered;

    public PlanWorld(string links, TerminalKind sink, PlanSituation situation)
    {
        _links = links;
        Sink = sink;
        Situation = situation;
        _array = [.. Enumerable.Range(1, situation.Size)];
        _list = [.. _array];
    }

    public TerminalKind Sink { get; }

    public PlanSituation Situation { get; }

    // The type of the elements behind the last link.
    public Type Element => Typed(_links.Length);

    public List<string> Log { get; } = [];

    public int Calls { get; private set; }

    // Behind a sink that reads numbers a Select keeps to numbers; elsewhere it turns an int into text and back.
    public static Type Mapped(TerminalKind sink, Type element) => sink switch
    {
        TerminalKind.SumNumber or TerminalKind.MinNumber or TerminalKind.MaxNumber => typeof(long?),
        TerminalKind.Sum or TerminalKind.Average or TerminalKind.Min or TerminalKind.Max => typeof(int),
        _ => element == typeof(int) ? typeof(string) : typeof(int),
    };

    // A sink of nullable numbers stands only behind a Select, which is what makes them.
    public static bool Fits(string links, TerminalKind sink) =>
        Mapped(sink, typeof(int)) != typeof(long?) || links.Contains('S', StringComparison.Ordinal);

    public static int Rank(object? value) => value switch
    {
        null => 0,
        string text => text.Sum(letter => letter),
        long wide => (int)wide,
        _ => (int)value,
    };

    public IEnumerable<int>? Source()
    {
        Log.Add("source");
        if (Situation.Absent == NoSource)
        {
            return null;
        }

        return Situation.Source switch
        {
            SourceKind.List => _list,
            SourceKind.Range => Enumerable.Range(1, Situation.Size),
            SourceKind.Repeat => Enumerable.Repeat(1, Situation.Size),
            _ => _array,
        };
    }

    // The first number of a generated root, logged as the source is.
    public int Start()
    {
        Log.Add("source");
        return 1;
    }

    public Delegate? Argument(int link)
    {
        Log.Add("argument " + link);
        return Situation.Absent == link ? null : Lambda(link);
    }

    // What a site passes to a link: its lambda, or the number of a count link.
    public object? Passed(int link)
    {
        if (_links[link] is not ('K' or 'T'))
        {
            return Argument(link);
        }

        Log.Add("argument " + link);
        return Situation.Counts[link];
    }

    public object? Given(int at, string name)
    {
        Log.Add("given " + name);
        return Situation.Absent == _links.Length + at ? null : PlanGiven.Of(this, name);
    }

    public void Made(int link) => Log.Add("made " + link);

    public void Terminal() => Log.Add("terminal");

    public bool Kept(string who, object? item)
    {
        Called(who, item);
        return ((Situation.Verdicts >> (_filtered++ % 64)) & 1) != 0;
    }

    // A disturbing lambda writes into the array and the list, so an element read too early or too late shows.
    public void Called(string who, object? item)
    {
        Log.Add(who + " takes " + (item ?? "null"));
        for (var at = 0; Situation.Disturbs && at < _array.Length; at++)
        {
            _array[at] += 10;
            if (at < _list.Count)
            {
                _list[at] += 10;
            }
        }

        Resize();
        if (Calls++ == Situation.ThrowAt)
        {
            throw new FormatException("thrown by " + who);
        }
    }

    // The first lambda call adds an element to the list or takes its last one, as the situation says.
    private void Resize()
    {
        if (Calls != 0 || Situation.Resizes == 0)
        {
            return;
        }

        if (Situation.Resizes > 0)
        {
            _list.Add(90);
        }
        else if (_list.Count > 0)
        {
            _list.RemoveAt(_list.Count - 1);
        }
    }

    private Type Typed(int link) => _links[..link].Aggregate(
        typeof(int), (element, letter) => letter == 'S' ? Mapped(Sink, element) : element);

    private Delegate Lambda(int link)
    {
        var element = Typed(link);
        if (_links[link] == 'W')
        {
            return element == typeof(string) ? Filter<string>(link)
                : element == typeof(int) ? Filter<int>(link) : Filter<long?>(link);
        }

        var result = Mapped(Sink, element);
        return element == typeof(string)
            ? Map<string, int>(link, item => (Rank(item) * 31) + link)
            : element == typeof(long?) ? Map<long?, long?>(link, item => item + link) : FromInt(link, result);
    }

    private Delegate FromInt(int link, Type result) =>
        result == typeof(string) ? Map<int, string>(link, item => "v" + item + "." + link)
        : result == typeof(int) ? Map<int, int>(link, item => (item * 3) + link)
        : Map<int, long?>(link, item => item % 3 == 0 ? null : (item * 3) + link);

    private Func<T, bool> Filter<T>(int link) => item => Kept("link " + link, item);

    private Func<TIn, TOut> Map<TIn, TOut>(int link, Func<TIn, TOut> map) => item =>
    {
        Called("link " + link, item);
        return map(item);
    };
}

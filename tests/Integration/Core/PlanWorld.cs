namespace LinqLite.Integration.Tests;

// The user's side of one run: the array and the lambdas, made from the chain as written, and a log of what they do.
internal sealed class PlanWorld(string links, PlanSituation situation)
{
    public const int NoSource = -1;

    private readonly int[]? _source =
        situation.Absent == NoSource ? null : [.. Enumerable.Range(1, situation.Size)];

    private int _filtered;

    public List<string> Log { get; } = [];

    public int Calls { get; private set; }

    public int[]? Source()
    {
        Log.Add("source");
        return _source;
    }

    public Delegate? Argument(int link)
    {
        Log.Add("argument " + link);
        return situation.Absent == link ? null : Lambda(link);
    }

    public void Made(int link) => Log.Add("made " + link);

    public void Terminal() => Log.Add("terminal");

    // The element is an int at the array and changes between int and string at every Select.
    private Delegate Lambda(int link)
    {
        var textual = links[..link].Count(letter => letter == 'S') % 2 == 1;
        return (links[link], textual) switch
        {
            ('W', false) => new Func<int, bool>(item => Kept(link, item)),
            ('W', true) => new Func<string, bool>(item => Kept(link, item)),
            ('S', false) => new Func<int, string>(item => Mapped(link, item, "v" + item + "." + link)),
            _ => new Func<string, int>(item => Mapped(link, item, (item.Sum(letter => letter) * 31) + link)),
        };
    }

    private bool Kept(int link, object item)
    {
        Called(link, item);
        return ((situation.Verdicts >> (_filtered++ % 64)) & 1) != 0;
    }

    private T Mapped<T>(int link, object item, T result)
    {
        Called(link, item);
        return result;
    }

    // A disturbing lambda writes into the array, so an element read too early or too late shows.
    private void Called(int link, object item)
    {
        Log.Add(link + " takes " + item);
        for (var at = 0; situation.Disturbs && at < _source!.Length; at++)
        {
            _source[at] += 10;
        }

        if (Calls++ == situation.ThrowAt)
        {
            throw new FormatException("thrown by link " + link);
        }
    }
}

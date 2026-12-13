using System.Globalization;

namespace LinqLite.Integration.Tests;

internal sealed class TraceModel
{
    private readonly List<string> calls = [];

    private int? predicateThrowsOn;

    private int? selectorThrowsOn;

    private int? terminalThrowsAt;

    private int terminalCalls;

    public int Round { get; set; }

    public string Log => string.Join(" ", calls);

    public void Reset(int? predicate, int? selector, int? terminal)
    {
        calls.Clear();
        Round = 0;
        terminalCalls = 0;
        predicateThrowsOn = predicate;
        selectorThrowsOn = selector;
        terminalThrowsAt = terminal;
    }

    public void Disarm()
    {
        predicateThrowsOn = null;
        selectorThrowsOn = null;
        terminalThrowsAt = null;
    }

    public void Equality(string kind) => calls.Add(kind);

    public string Predicate(string tag, int x, bool answer)
    {
        calls.Add(tag + "(" + x + ")");
        return Answer(x == predicateThrowsOn, answer);
    }

    public string PredicateKeyed(string tag, string shown, int key, bool answer)
    {
        calls.Add(tag + "(" + shown + ")");
        return Answer(key == predicateThrowsOn, answer);
    }

    public string Terminal(string tag, int x, bool answer)
    {
        calls.Add(tag + "(" + x + ")");
        return Answer(TerminalArmed(x), answer);
    }

    public string TerminalKeyed(string tag, string shown, int key, bool answer)
    {
        calls.Add(tag + "(" + shown + ")");
        return Answer(TerminalArmed(key), answer);
    }

    public string Map(string tag, int x, int answer)
    {
        calls.Add(tag + "(" + x + ")");
        return Answer(x == selectorThrowsOn, answer);
    }

    public string MapKeyed(string tag, string shown, int key, int answer)
    {
        calls.Add(tag + "(" + shown + ")");
        return Answer(key == selectorThrowsOn, answer);
    }

    private bool TerminalArmed(int key)
    {
        terminalCalls++;
        return key == predicateThrowsOn || (terminalThrowsAt is not null && terminalCalls == terminalThrowsAt);
    }

    private static string Answer(bool armed, bool answer) => armed ? "!" : answer ? "T" : "F";

    private static string Answer(bool armed, int answer) =>
        armed ? "!" : answer.ToString(CultureInfo.InvariantCulture);
}

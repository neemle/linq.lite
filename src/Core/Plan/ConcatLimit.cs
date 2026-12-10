namespace Neemle.LinqLite.Core.Plan;

public static class ConcatLimit
{
    public const int Most = 101;

    public const string Reason =
        "a run of this many Concat calls is out of scope: the generated form of 101 or more is not composed";
}

namespace Neemle.LinqLite.Core.Plan;

public static class ConcatLimit
{
    public const int Most = 201;

    public const string Reason =
        "a run of this many Concat calls is out of scope: the generated form of a run of this length is not composed";
}

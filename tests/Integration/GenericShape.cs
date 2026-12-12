namespace LinqLite.Integration.Tests;

internal sealed record GenericShape(
    string Name,
    string Chain,
    string Terminal,
    string Result,
    bool Second = false,
    string Argument = "")
{
    public bool IsList => Terminal == "ToList";

    public int Interceptors => Chain.Split('.').Length;

    public string Parameters =>
        "Func<@E, bool> p, Func<@E, @E> g, Func<@E, int> i, Func<int, bool> r"
        + (Second ? ", Func<@E, @U> h, Func<@U, int> k, Func<@U, bool> q" : string.Empty);

    public string TypeParameters => Second ? "<E, U>" : "<E>";

    public override string ToString() => Name;
}

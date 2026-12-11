namespace LinqLite.Integration.Tests;

internal sealed record GenericShape(string Name, string Chain, string Terminal, string Result, bool Second = false)
{
    public bool IsList => Terminal == "ToList";

    public int Interceptors => Chain.Split('.').Length;

    public string Parameters =>
        "Func<@E, bool> p, Func<@E, @E> g, Func<@E, int> i"
        + (Second ? ", Func<@E, @U> h, Func<@U, int> k" : string.Empty);

    public string TypeParameters => Second ? "<E, U>" : "<E>";

    public override string ToString() => Name;
}

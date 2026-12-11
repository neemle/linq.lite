namespace LinqLite.Integration.Tests;

internal sealed record GenericThrowCase(string Name, string Result, string Chain, string First, string Second)
{
    public override string ToString() => Name;
}

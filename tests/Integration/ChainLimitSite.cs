namespace LinqLite.Integration.Tests;

internal sealed record ChainLimitSite(ChainLimitShape Shape, int Calls)
{
    public bool IsOver => Shape.Generic && Shape.Links.Contains('N') && Calls > ChainLimitPrograms.Limit;
}

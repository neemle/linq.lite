using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

internal static class DefaultOracle
{
    public static OracleProgram Program { get; } = OracleProgram.Build();
}

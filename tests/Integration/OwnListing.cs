using System.Reflection;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class OwnListing
{
    private static readonly Lazy<IReadOnlyList<TestCase>> Real = new(Read);

    public static IReadOnlyList<TestCase> Cases => Real.Value;

    public static string Executable()
    {
        var name = Assembly.GetExecutingAssembly().GetName().Name ?? throw new InvalidOperationException("no name");
        return Path.Combine(AppContext.BaseDirectory, name);
    }

    private static IReadOnlyList<TestCase> Read()
    {
        return TestListing.Read(Executable());
    }
}

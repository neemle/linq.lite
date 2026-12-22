using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RedeclaredNameTests
{
    private const string Program = """
        using System.Linq;

        var array = new[] { 1, 2, 3 };
        var list = new System.Collections.Generic.List<int>(array);
        System.Console.WriteLine(array.Where(x => x > 1).Count());
        System.Console.WriteLine(array.Where(x => x > 1).ToList().Count);
        System.Console.WriteLine(list.Select(x => x + 1).ToList()[0]);
        System.Console.WriteLine(list.Select(x => x + 1).Where(x => x > 2).Sum());
        System.Console.WriteLine(list.Select(x => x + 1).Where(x => x > 1).Single(x => x > 3));
        System.Console.WriteLine(array.Select(x => x).Select(x => x).Where(x => true).Last(x => x > 1));
        System.Console.WriteLine(Run.Chains(array));
        try { System.Console.WriteLine(array.Where(x => false).First()); }
        catch (System.Exception e) { System.Console.WriteLine(e.GetType().FullName + " " + e.Message); }
        System.Func<int, bool> missing = null!;
        try { System.Console.WriteLine(array.Where(missing).Count()); }
        catch (System.Exception e) { System.Console.WriteLine(e.GetType().FullName + " " + e.Message); }

        static class Run
        {
            public static int Chains<T>(T[] values) =>
                values.Where(x => true).Count() + values.Select(x => x).Where(x => true).ToList().Count;
        }

        class NotSupportedException
        {
        }

        class ArgumentNullException
        {
        }

        class Interlocked
        {
        }

        class Volatile
        {
        }

        class Environment
        {
        }

        class Attribute
        {
        }

        class AttributeUsage
        {
        }

        class AttributeUsageAttribute : System.Attribute
        {
        }

        class AttributeTargets
        {
        }

        class IEnumerable
        {
        }

        class IEnumerable<T>
        {
        }

        class IEnumerator
        {
        }

        class IEnumerator<T>
        {
        }
        """;

    [Fact]
    public void TypesOfTheConsumerNamedLikeFrameworkTypesDoNotReachTheGeneratedCode()
    {
        var result = Parity.Intercepted(Program);

        Assert.Null(result.Failure);
        Assert.NotEqual(0, Parity.InterceptorCount(result));
        Assert.DoesNotContain(
            ReportReader.Chains(Harness.Report(Program).Report),
            entry => entry.Id == LinqLite.Generator.ReportDescriptors.RefusedId);
    }
}

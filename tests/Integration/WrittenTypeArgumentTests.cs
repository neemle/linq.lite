using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Every type the generated code writes is one it can name there: unsafe for a pointer, bound for a type parameter.
public sealed class WrittenTypeArgumentTests
{
    private const string Keyed = """
        using System;
        using System.Linq;

        unsafe
        {
            int[] a = { 1 };
            int[] b = { 2 };
            int*[] key = new int*[1];

            Console.WriteLine(a.UnionBy(b, _ => key).Count());
        }
        """;

    private const string Shadowed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(Cache<string>.Count<int>());

        static class Cache<T> where T : notnull
        {
            static Dictionary<K, T> Keys<K>() where K : notnull => new();

            static Dictionary<T, K> Values<K>() => new();

        #pragma warning disable CS0693
            public static int Count<T>() where T : notnull =>
                Keys<T>().Keys.Where(_ => true).Count() + Values<T>().Values.Where(_ => true).Count();
        #pragma warning restore CS0693
        }
        """;

    [Fact]
    public void AnArrayOfPointersThatOnlyAKeySelectorReturnsBuildsAndAnswers()
    {
        var on = OffAndOn.Run(Keyed, "-p:AllowUnsafeBlocks=true", "-p:ReportOn=true");

        Assert.Contains(BuildDiagnostic.Read(on.ErrorLog), d => d.Id == ReportDescriptors.InterceptedId);
    }

    [Fact]
    public void ATypeParameterThatAnotherOfTheSameNameShadowsIsNotTakenForIt()
    {
        var generated = Harness.Run(Shadowed);

        Assert.Empty(generated.Diagnostics);
        Parity.AssertSame(Harness.Classic(Shadowed), generated);
    }
}

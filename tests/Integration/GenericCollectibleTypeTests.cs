using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericCollectibleTypeTests
{
    private const string Program = """
        using System;
        using System.Linq;
        using System.Reflection;
        using System.Reflection.Emit;
        using System.Runtime.CompilerServices;

        var weak = Build();
        for (var round = 0; round < 10 && weak.IsAlive; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Console.WriteLine("alive " + weak.IsAlive);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference Build()
        {
            var name = new AssemblyName("Dyn");
            var assembly = AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.RunAndCollect);
            var builder = assembly.DefineDynamicModule("Dyn")
                .DefineType("Result", TypeAttributes.Public | TypeAttributes.Class);
            builder.DefineDefaultConstructor(MethodAttributes.Public);
            var type = builder.CreateType();
            var factory = typeof(G).GetMethod("Factory")!.MakeGenericMethod(type).Invoke(null, null)!;
            var run = typeof(G).GetMethod("Run")!.MakeGenericMethod(typeof(int), type);
            var arguments = new object[] { new[] { 1, 2 }, (Func<int, int>)(x => x), factory };
            for (var call = 0; call < 3; call++)
                Console.WriteLine("answer " + (run.Invoke(null, arguments) is not null));
            return new WeakReference(type);
        }

        static class G
        {
            public static Func<int, U> Factory<U>() => x => Activator.CreateInstance<U>();

            public static U Run<T, U>(T[] a, Func<T, T> f, Func<T, U> g) =>
                a.Select(f).Select(g).ElementAtOrDefault(0)!;
        }
        """;

    [Fact]
    public void ACollectibleTypeUsedAsTheLastResultOfAGenericChainIsNotKeptAliveByTheSite()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Contains(generated.GeneratedSources, text => text.Contains("IsCollectible", StringComparison.Ordinal));
        Assert.Equal(classic.Output, generated.Output);
        Assert.Contains("alive False", generated.Output, StringComparison.Ordinal);
    }
}

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;

namespace LinqLite.Integration.Tests;

// A built program of chains, loaded into a load context of its own.
internal sealed class RandomChainLoaded : IDisposable
{
    private readonly AssemblyLoadContext context = new("random-chains", isCollectible: true);

    private readonly Assembly assembly;

    public RandomChainLoaded(byte[] image)
    {
        using var stream = new MemoryStream(image);
        assembly = context.LoadFromStream(stream);
    }

    public static bool HoldsInterceptor(byte[] image)
    {
        using var reader = new PEReader(new MemoryStream(image));
        var metadata = reader.GetMetadataReader();
        return metadata.TypeDefinitions.Any(handle => Named(metadata, metadata.GetTypeDefinition(handle).Name))
            || metadata.TypeReferences.Any(handle => Named(metadata, metadata.GetTypeReference(handle).Name));
    }

    // The generator declares the attribute as a file type, whose name the compiler writes behind a prefix.
    private static bool Named(MetadataReader metadata, StringHandle name) =>
        metadata.GetString(name).EndsWith("InterceptsLocationAttribute", StringComparison.Ordinal);

    public Func<int[], int[], int, string> Run(int chain) => Method<Func<int[], int[], int, string>>(chain, "Run");

    public Func<int[], int[], long> Measure(int chain) => Method<Func<int[], int[], long>>(chain, "Measure");

    public void Dispose() => context.Unload();

    private T Method<T>(int chain, string name)
        where T : Delegate =>
        assembly.GetType("Fuzzed.C" + chain, throwOnError: true)!.GetMethod(name)!.CreateDelegate<T>();
}

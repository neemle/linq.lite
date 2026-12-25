using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neemle.LinqLite.Tools;

// What the types of the shared framework are, by metadata name. A name it does not know is neither kind.
internal static class LibraryTypes
{
    private static readonly Lazy<CSharpCompilation> Framework = new(Load);

    private static readonly ConcurrentDictionary<string, INamedTypeSymbol?> Known = new(StringComparer.Ordinal);

    public static bool IsValueType(string name) => Symbol(name)?.IsValueType == true;

    public static bool IsReferenceType(string name) => Symbol(name)?.IsReferenceType == true;

    public static bool IsDelegate(string name) => Symbol(name)?.TypeKind == TypeKind.Delegate;

    private static INamedTypeSymbol? Symbol(string name) =>
        Known.GetOrAdd(name, static wanted => Framework.Value.GetTypesByMetadataName(wanted).FirstOrDefault());

    private static CSharpCompilation Load()
    {
        var folder = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var loaded = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty;
        var files = loaded.Split(Path.PathSeparator)
            .Where(file => Path.GetDirectoryName(file) == folder)
            .Select(file => MetadataReference.CreateFromFile(file));
        return CSharpCompilation.Create(nameof(LibraryTypes), references: files);
    }
}

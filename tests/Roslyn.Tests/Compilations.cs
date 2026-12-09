using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Small compilations for the tests of the front: one source text, the references of the running framework, and the syntax and the semantic model of the tree. Compile errors are not an error here: the model binds what it can, and a lambda that the
// compiler refuses (a ref local captured, for example) still has the symbols the front reads.
internal static class Compilations
{
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Where(p => Path.GetFileName(p) is "System.Private.CoreLib.dll" or "System.Runtime.dll" or "System.Linq.dll" or "System.Collections.dll" or "System.Collections.NonGeneric.dll" or "netstandard.dll").Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToArray();

    internal sealed record Result(SyntaxTree Tree, SemanticModel Model, Compilation Compilation)
    {
        internal T First<T>() where T : SyntaxNode => Tree.GetRoot().DescendantNodes().OfType<T>().First();
    }

    internal static Result Of(string source, bool checkedArithmetic = false)
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, checkOverflow: checkedArithmetic, nullableContextOptions: NullableContextOptions.Enable);
        var compilation = CSharpCompilation.Create("probe", [tree], References, options);
        return new Result(tree, compilation.GetSemanticModel(tree), compilation);
    }

    internal static Result CoreLibAliased(string source, params string[] aliases)
    {
        var references = References.Select(
            r => r is PortableExecutableReference { FilePath: { } path } core
                && Path.GetFileName(path) == "System.Private.CoreLib.dll" ? core.WithAliases(aliases) : r);
        var tree = CSharpSyntaxTree.ParseText(source);
        var options = new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);
        var compilation = CSharpCompilation.Create("probe", [tree], references, options);
        return new Result(tree, compilation.GetSemanticModel(tree), compilation);
    }

    // The source with a second assembly built here from the source `referenced`, referenced under the extern alias.
    internal static Result Referencing(
        string source, string alias, string referenced, byte[]? publicKey = null)
    {
        var tree = CSharpSyntaxTree.ParseText(referenced);
        var libraryOptions = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        if (publicKey != null) libraryOptions = libraryOptions.WithCryptoPublicKey([.. publicKey]).WithDelaySign(true);
        var library = CSharpCompilation.Create("referenced", [tree], References, libraryOptions);
        using var image = new MemoryStream();
        var emitted = library.Emit(image);
        if (!emitted.Success) throw new InvalidOperationException(string.Join("; ", emitted.Diagnostics));
        var reference = MetadataReference.CreateFromImage(image.ToArray()).WithAliases([alias]);
        var consumer = CSharpSyntaxTree.ParseText(source);
        var options = new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);
        var compilation = CSharpCompilation.Create("probe", [consumer], [.. References, reference], options);
        return new Result(consumer, compilation.GetSemanticModel(consumer), compilation);
    }

    // The predicate lambda of `a.Count(<predicate>)` in a method that has the parameters a, cap, limit, wide, a ref and an in parameter.
    internal static Result Predicate(string predicate)
    {
        var source = $$"""
            using System;
            using System.Linq;
            public struct V { public int N; public V(int n) { N = n; } public static int operator +(V left, V right) => left.N + right.N; }
            public static class C
            {
                public static int Probe(int[] a, int cap, int limit, long wide, ref int r, in int n)
                {
                    return a.Count({{predicate}});
                }
                private static int Calls(int x) => x;
            }
            """;
        return Of(source);
    }
}
